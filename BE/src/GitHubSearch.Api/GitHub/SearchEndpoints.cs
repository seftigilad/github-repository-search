using GitHubSearch.Api.Sessions;

namespace GitHubSearch.Api.GitHub;

/// <summary>
/// /api/repositories: repository search, done on the server against the GitHub API.
/// </summary>
public static class SearchEndpoints
{
    private const int MaxQueryLength = 256; // GitHub rejects longer search queries.
    private const int MaxPerPage = 100;     // GitHub's own page-size limit.
    private const int DefaultPerPage = 30;

    public static IEndpointRouteBuilder MapSearchEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/api/repositories")
            .WithTags("Repositories")
            .RequireUserSession()
            .MapGet("/search", Search)
            .WithSummary("Searches GitHub repositories by keyword.");

        return app;
    }

    /// <param name="q">The search keyword(s), e.g. "angular".</param>
    /// <param name="page">1-based page number (default 1).</param>
    /// <param name="perPage">Results per page, 1-100 (default 30).</param>
    private static async Task<IResult> Search(
        string? q,
        int? page,
        int? perPage,
        IGitHubClient gitHub,
        CancellationToken cancellationToken)
    {
        var query = q?.Trim() ?? string.Empty;
        var pageNumber = page ?? 1;
        var pageSize = perPage ?? DefaultPerPage;

        var errors = new Dictionary<string, string[]>();
        if (query.Length == 0)
            errors[nameof(q)] = ["A search keyword is required."];
        else if (query.Length > MaxQueryLength)
            errors[nameof(q)] = [$"The search keyword must be at most {MaxQueryLength} characters."];
        if (pageNumber < 1)
            errors[nameof(page)] = ["Page must be 1 or greater."];
        if (pageSize is < 1 or > MaxPerPage)
            errors[nameof(perPage)] = [$"perPage must be between 1 and {MaxPerPage}."];

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        // GitHub errors are thrown as GitHubApiException and handled by GitHubExceptionHandler.
        var result = await gitHub.SearchRepositoriesAsync(query, pageNumber, pageSize, cancellationToken);
        return Results.Ok(result);
    }
}
