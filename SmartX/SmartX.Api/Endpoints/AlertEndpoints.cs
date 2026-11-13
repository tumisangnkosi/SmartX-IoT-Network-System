using SmartX.Api.Services;

namespace SmartX.Api.Endpoints;

public static class AlertEndpoints
{
    public static void MapAlertEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/alerts").WithTags("Alerts").RequireAuthorization(); 

        // GET /api/alerts — most recent mesh health alerts, newest first
        group.MapGet("/", (AlertMonitorService monitor) =>
        {
            return Results.Ok(monitor.GetRecentAlerts());
        });
    }
}
