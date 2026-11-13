
using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Models;
using SmartX.Api.Services;

namespace SmartX.Api.Endpoints;

public static class CommandEndpoints
{
    public record CommandRequest(
        int SensorDeviceId,
        string CommandType,
        string NewState,
        Guid AlertCorrelationId);

    public static void MapCommandEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/commands")
            .WithTags("Commands")
            .RequireAuthorization();

        // POST /api/commands - issue a manual override
        group.MapPost("/", async (
            CommandRequest request,
            SmartXDbContext db,
            RealTimeDataStore dataStore,
            AlertMonitorService alertMonitor) =>
        {
            if (request.AlertCorrelationId == Guid.Empty)
            {
                return Results.BadRequest(
                    "A valid alert must be selected before issuing a command.");
            }

            var alert = alertMonitor.GetAlertByCorrelationId(
                request.AlertCorrelationId);

            if (alert is null)
            {
                return Results.BadRequest(
                    "The selected alert could not be found.");
            }

            if (alert.SensorDeviceId != request.SensorDeviceId)
            {
                return Results.BadRequest(
                    "The selected device does not match the alert.");
            }

            bool exists = await db.SensorDevices
                .AnyAsync(s => s.Id == request.SensorDeviceId);

            if (!exists)
            {
                return Results.NotFound(
                    "The selected sensor device does not exist.");
            }

            try
            {
                var command = dataStore.IssueCommand(
                    request.SensorDeviceId,
                    request.CommandType,
                    request.NewState);

                // Save the command and the alert that prompted it.
                db.AlertActionHistories.Add(new AlertActionHistory
                {
                    AlertCorrelationId = alert.CorrelationId,
                    AlertType = alert.AlertType,
                    SensorDeviceId = alert.SensorDeviceId,
                    ActionType = "Command",
                    ActionValue = request.CommandType,
                    CommandState = request.NewState,
                    TimestampUtc = DateTime.UtcNow
                });

                await db.SaveChangesAsync();

                return Results.Ok(command);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
        });

        // POST /api/commands/undo - undo the latest command
        group.MapPost("/undo", (RealTimeDataStore dataStore) =>
        {
            var command = dataStore.UndoLastCommand();

            if (command is null)
            {
                return Results.BadRequest(
                    "There are no commands available to undo.");
            }

            return Results.Ok(command);
        });

        // GET /api/commands/history - list command history
        group.MapGet("/history", (RealTimeDataStore dataStore) =>
        {
            return Results.Ok(dataStore.GetCommandHistory());
        });
    }
}
