using System.Net;

namespace GitHubSearch.Api.GitHub;

/// <summary>
/// Thrown when GitHub answers with an error status (rate limit, invalid query, outage...).
/// <see cref="GitHubExceptionHandler"/> turns it into a ProblemDetails response.
/// </summary>
public sealed class GitHubApiException(HttpStatusCode statusCode, string message, bool isRateLimited = false)
    : Exception(message)
{
    /// <summary>The status code GitHub returned.</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>True if GitHub refused the request because the rate limit was reached.</summary>
    public bool IsRateLimited { get; } = isRateLimited;
}
