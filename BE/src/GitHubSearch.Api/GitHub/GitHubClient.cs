using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GitHubSearch.Api.GitHub;

/// <summary>Calls the GitHub REST API from the server side.</summary>
public interface IGitHubClient
{
    /// <summary>Searches public repositories (GET /search/repositories?q=...).</summary>
    Task<RepositorySearchResult> SearchRepositoriesAsync(string query, int page, int perPage, CancellationToken cancellationToken);
}

/// <summary>
/// Typed HttpClient for GitHub. Base address, headers and timeout are set where it is
/// registered (<see cref="GitHubServiceExtensions"/>).
/// </summary>
public sealed class GitHubClient(HttpClient httpClient, ILogger<GitHubClient> logger) : IGitHubClient
{
    public async Task<RepositorySearchResult> SearchRepositoriesAsync(
        string query, int page, int perPage, CancellationToken cancellationToken)
    {
        // Escape the keyword so characters like '&', '#' or spaces cannot break the URL.
        var url = $"search/repositories?q={Uri.EscapeDataString(query)}&page={page}&per_page={perPage}";

        HttpResponseMessage response;
        try
        {
            response = await httpClient.GetAsync(url, cancellationToken);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient.Timeout elapsed (the caller did not cancel).
            throw new GitHubApiException(HttpStatusCode.GatewayTimeout, "GitHub did not respond in time.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Could not reach GitHub");
            throw new GitHubApiException(HttpStatusCode.BadGateway, "Could not reach GitHub.");
        }

        using var _ = response;

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }

        var body = await response.Content.ReadFromJsonAsync<GitHubSearchResponse>(cancellationToken)
            ?? throw new GitHubApiException(HttpStatusCode.BadGateway, "GitHub returned an empty response.");

        return new RepositorySearchResult(
            body.TotalCount,
            body.IncompleteResults,
            page,
            perPage,
            body.Items ?? []);
    }

    /// <summary>Reads GitHub's error body ({"message": "..."}) and wraps it in a <see cref="GitHubApiException"/>.</summary>
    private async Task<GitHubApiException> CreateExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var message = $"GitHub returned {(int)response.StatusCode} {response.ReasonPhrase}.";
        try
        {
            using var error = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);

            if (error.RootElement.TryGetProperty("message", out var msg) && msg.GetString() is { Length: > 0 } text)
            {
                message = text;
            }
        }
        catch (JsonException)
        {
            // Body was not JSON; keep the generic message.
        }

        // GitHub signals rate limiting with 429, or with 403 and no requests left.
        var isRateLimited = response.StatusCode == HttpStatusCode.TooManyRequests
            || (response.StatusCode == HttpStatusCode.Forbidden
                && response.Headers.TryGetValues("x-ratelimit-remaining", out var remaining)
                && remaining.FirstOrDefault() == "0");

        logger.LogWarning("GitHub search failed with {StatusCode}: {Message}", (int)response.StatusCode, message);
        return new GitHubApiException(response.StatusCode, message, isRateLimited);
    }
}
