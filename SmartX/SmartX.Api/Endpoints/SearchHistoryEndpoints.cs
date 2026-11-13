
using SmartX.Api.Data;
using SmartX.Api.Models;
using SmartX.Api.Services;

namespace SmartX.Api.Endpoints;

public static class SearchHistoryEndpoints
{
    public record SearchRequest(
        string SearchTerm,
        Guid AlertCorrelationId);

    public static void MapSearchHistoryEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/search-history")
            .WithTags("Search History")
            .RequireAuthorization();

        group.MapPost("/", async (
            SearchRequest request,
            SmartXDbContext db,
            RealTimeDataStore dataStore,
            AlertMonitorService alertMonitor) =>
        {
            if (string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                return Results.BadRequest(
                    "Search term is required.");
            }

            if (request.SearchTerm.Length > 100)
            {
                return Results.BadRequest(
                    "Search term is too long.");
            }

            if (request.AlertCorrelationId == Guid.Empty)
            {
                return Results.BadRequest(
                    "A valid alert must be selected before recording a search.");
            }

            var alert = alertMonitor.GetAlertByCorrelationId(
                request.AlertCorrelationId);

            if (alert is null)
            {
                return Results.BadRequest(
                    "The selected alert could not be found.");
            }

            // Preserve the existing in-memory search history.
            dataStore.RecordSearch(request.SearchTerm);

            // Persist the search and its associated alert.
            db.AlertActionHistories.Add(new AlertActionHistory
            {
                AlertCorrelationId = alert.CorrelationId,
                AlertType = alert.AlertType,
                SensorDeviceId = alert.SensorDeviceId,
                ActionType = "Search",
                ActionValue = request.SearchTerm.Trim(),
                TimestampUtc = DateTime.UtcNow
            });

            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                Message = "Search recorded successfully."
            });
        });

        group.MapGet("/", (RealTimeDataStore dataStore) =>
        {
            return Results.Ok(dataStore.GetSearchHistory());
        });
    }
}
