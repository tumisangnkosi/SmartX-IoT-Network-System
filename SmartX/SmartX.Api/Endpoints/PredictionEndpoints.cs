using SmartX.Api.Services;

namespace SmartX.Api.Endpoints;

public static class PredictionEndpoints
{
    public static void MapPredictionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/insights")
            .WithTags("Automated Insights")
            .RequireAuthorization();

        // GET /api/insights
        group.MapGet("/", (PredictionService predictionService) =>
        {
            return Results.Ok(predictionService.GetInsights());
        });
    }
}
