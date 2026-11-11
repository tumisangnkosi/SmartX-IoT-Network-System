using SmartX.Api.Services;

namespace SmartX.Api.Endpoints;

public static class SearchHistoryEndpoints
{
    public record SearchRequest(string SearchTerm);

    public static void MapSearchHistoryEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/search-history")
            .WithTags("Search History")
            .RequireAuthorization();

        group.MapPost("/", (
            SearchRequest request,
            RealTimeDataStore dataStore) =>
        {
            if (string.IsNullOrWhiteSpace(request.SearchTerm))
                return Results.BadRequest("Search term is required.");

            if (request.SearchTerm.Length > 100)
                return Results.BadRequest("Search term is too long.");

            dataStore.RecordSearch(request.SearchTerm);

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
