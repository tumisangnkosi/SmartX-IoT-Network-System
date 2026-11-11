using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Services;

namespace SmartX.Api.Endpoints;

public static class CommandEndpoints
{
    public record CommandRequest(
        int SensorDeviceId,
        string CommandType,
        string NewState);

    public static void MapCommandEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/commands")
            .WithTags("Commands")
            .RequireAuthorization();

        // POST /api/commands - issue a manual override
        group.MapPost("/", async (
            CommandRequest request,
            SmartXDbContext db,
            RealTimeDataStore dataStore) =>
        {
            // Only registered devices can receive commands.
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
