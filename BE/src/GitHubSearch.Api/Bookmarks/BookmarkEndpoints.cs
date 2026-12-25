using System.Text.Json;
using GitHubSearch.Api.Sessions;
using Microsoft.AspNetCore.Mvc;

namespace GitHubSearch.Api.Bookmarks;

/// <summary>
/// /api/bookmarks: the user's bookmarked repositories, kept in their session.
/// </summary>
public static class BookmarkEndpoints
{
    private const int MaxBookmarksPerSession = 500;

    // A GitHub repository object is a few KB; anything far bigger is not one.
    private const long MaxBookmarkBodyBytes = 64 * 1024;

    public static IEndpointRouteBuilder MapBookmarkEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/bookmarks")
            .WithTags("Bookmarks")
            .RequireUserSession();

        group.MapGet("/", GetAll)
            .WithSummary("Lists the bookmarked repositories, newest first.");

        group.MapPost("/", Add)
            .WithMetadata(new RequestSizeLimitAttribute(MaxBookmarkBodyBytes))
            .WithSummary("Bookmarks a repository. The body is the entire search result item.");

        group.MapDelete("/{id:long}", Remove)
            .WithSummary("Removes a bookmark by GitHub repository id.");

        return app;
    }

    private static IResult GetAll(HttpContext httpContext) =>
        Results.Ok(httpContext.GetUserSession().GetBookmarks());

    /// <summary>
    /// Stores the whole repository object the client got from the search.
    /// Idempotent: bookmarking the same repository again returns the existing bookmark with 200.
    /// </summary>
    private static IResult Add(JsonElement repository, HttpContext httpContext, TimeProvider timeProvider)
    {
        // The repository's GitHub "id" is the bookmark key, so it must be there.
        if (repository.ValueKind != JsonValueKind.Object
            || !repository.TryGetProperty("id", out var idElement)
            || !idElement.TryGetInt64(out var id))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["id"] = ["The body must be a GitHub repository object with a numeric \"id\"."],
            });
        }

        var session = httpContext.GetUserSession();

        // Cap the number of bookmarks so one session cannot use unbounded memory.
        if (session.BookmarkCount >= MaxBookmarksPerSession && !session.HasBookmark(id))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Too many bookmarks",
                detail: $"You can keep at most {MaxBookmarksPerSession} bookmarks. Remove some first.");
        }

        var (bookmark, created) = session.AddBookmark(id, repository, timeProvider.GetUtcNow());

        return created
            ? Results.Created($"/api/bookmarks/{id}", bookmark)
            : Results.Ok(bookmark);
    }

    private static IResult Remove(long id, HttpContext httpContext) =>
        httpContext.GetUserSession().RemoveBookmark(id)
            ? Results.NoContent()
            : Results.NotFound();
}
