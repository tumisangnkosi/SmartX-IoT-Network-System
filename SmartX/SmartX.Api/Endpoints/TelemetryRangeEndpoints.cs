using SmartX.Api.Services;

namespace SmartX.Api.Endpoints;

public static class TelemetryRangeEndpoints
{
    public static void MapTelemetryRangeEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/telemetry")
            .WithTags("Historical Telemetry")
            .RequireAuthorization();

        // GET /api/telemetry/1/range
        group.MapGet("/{sensorDeviceId:int}/range", (
            int sensorDeviceId,
            DateTimeOffset fromUtc,
            DateTimeOffset toUtc,
            TelemetryHistoryIndex history) =>
        {
            if (sensorDeviceId <= 0)
            {
                return Results.BadRequest(
                    "Sensor ID must be greater than zero.");
            }

            if (fromUtc > toUtc)
            {
                return Results.BadRequest(
                    "Start date must be before end date.");
            }

            if (toUtc - fromUtc > TimeSpan.FromDays(3660))
            {
                return Results.BadRequest(
                    "The requested date range is too large.");
            }

            var readings = history.Range(
                sensorDeviceId,
                fromUtc.UtcDateTime,
                toUtc.UtcDateTime);

            var stats = history.Stats(sensorDeviceId);

            return Results.Ok(new
            {
                SensorDeviceId = sensorDeviceId,
                FromUtc = fromUtc.UtcDateTime,
                ToUtc = toUtc.UtcDateTime,
                TotalReadings = readings.Count,
                TreeCount = stats.Count,
                TreeHeight = stats.Height,
                Readings = readings
            });
        })
        .WithName("GetTelemetryRange")
        .WithSummary(
            "Retrieve historical telemetry using an AVL tree")
        .WithDescription(
            "Returns timestamp-filtered readings for a sensor " +
            "using its self-balancing AVL telemetry index.");
    }
}
