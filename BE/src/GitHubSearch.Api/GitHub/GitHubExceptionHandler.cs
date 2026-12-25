using System.Net;
using Microsoft.AspNetCore.Diagnostics;

namespace GitHubSearch.Api.GitHub;

/// <summary>
/// Turns <see cref="GitHubApiException"/> into a clear ProblemDetails response, so the
/// client can tell "you hit the rate limit" from "your query is invalid" from "GitHub is down".
/// </summary>
public sealed class GitHubExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not GitHubApiException gitHubException)
        {
            return false; // Not ours: let the default handler return a generic 500.
        }

        var (status, title) = gitHubException switch
        {
            { IsRateLimited: true } => (StatusCodes.Status429TooManyRequests, "GitHub rate limit reached"),
            { StatusCode: HttpStatusCode.UnprocessableEntity } => (StatusCodes.Status400BadRequest, "Invalid search"),
            { StatusCode: HttpStatusCode.GatewayTimeout } => (StatusCodes.Status504GatewayTimeout, "GitHub timed out"),
            _ => (StatusCodes.Status502BadGateway, "GitHub request failed"),
        };

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = status, Title = title, Detail = gitHubException.Message },
        });
    }
}
