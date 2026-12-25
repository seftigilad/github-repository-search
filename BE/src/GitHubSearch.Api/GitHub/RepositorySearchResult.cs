using System.Text.Json;
using System.Text.Json.Serialization;

namespace GitHubSearch.Api.GitHub;

/// <summary>
/// One page of repository search results, as returned to the client.
/// </summary>
/// <param name="TotalCount">Number of matches GitHub reports (it only lets you page through the first 1000).</param>
/// <param name="IncompleteResults">True if GitHub stopped the search early (timeout on its side).</param>
/// <param name="Page">The page that was returned (1-based).</param>
/// <param name="PerPage">Page size.</param>
/// <param name="Items">
/// The repositories, exactly as GitHub returned them (snake_case fields such as
/// <c>full_name</c> and <c>owner.avatar_url</c>). They are passed through untouched so the
/// client can bookmark the entire result.
/// </param>
public sealed record RepositorySearchResult(
    int TotalCount,
    bool IncompleteResults,
    int Page,
    int PerPage,
    IReadOnlyList<JsonElement> Items);

/// <summary>Shape of GitHub's raw search response; used only for deserialization.</summary>
internal sealed record GitHubSearchResponse(
    [property: JsonPropertyName("total_count")] int TotalCount,
    [property: JsonPropertyName("incomplete_results")] bool IncompleteResults,
    [property: JsonPropertyName("items")] List<JsonElement>? Items);
