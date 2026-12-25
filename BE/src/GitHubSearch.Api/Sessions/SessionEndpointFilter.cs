using Microsoft.IdentityModel.JsonWebTokens;

namespace GitHubSearch.Api.Sessions;

/// <summary>
/// Runs before endpoints that need the user's session. It reads the session id from the
/// JWT "sid" claim, loads the session and puts it in <see cref="HttpContext.Items"/>.
/// If the session is gone (expired, logged out or server restarted) the request gets
/// 401, which tells the client to log in again.
/// </summary>
public sealed class SessionEndpointFilter(ISessionStore store) : IEndpointFilter
{
    private const string ItemKey = nameof(UserSession);

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var sessionId = httpContext.User.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;

        if (string.IsNullOrEmpty(sessionId) || !store.TryGet(sessionId, out var session))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Session expired",
                detail: "Your session is no longer active. Please log in again.");
        }

        httpContext.Items[ItemKey] = session;
        return await next(context);
    }

    /// <summary>Gets the session the filter loaded for this request.</summary>
    public static UserSession GetSession(HttpContext httpContext) =>
        httpContext.Items[ItemKey] as UserSession
        ?? throw new InvalidOperationException($"{nameof(SessionEndpointFilter)} must run before this endpoint.");
}

public static class SessionHttpContextExtensions
{
    /// <summary>The current user's session. Only valid on endpoints that use <see cref="SessionEndpointFilter"/>.</summary>
    public static UserSession GetUserSession(this HttpContext httpContext) => SessionEndpointFilter.GetSession(httpContext);

    /// <summary>Requires a valid JWT and a live session for every endpoint in the group.</summary>
    public static RouteGroupBuilder RequireUserSession(this RouteGroupBuilder group)
    {
        group.RequireAuthorization().AddEndpointFilter<SessionEndpointFilter>();
        return group;
    }
}
