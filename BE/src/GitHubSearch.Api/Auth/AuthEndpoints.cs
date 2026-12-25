using GitHubSearch.Api.Sessions;

namespace GitHubSearch.Api.Auth;

/// <summary>Login request. This demo has no user database: any valid user name is accepted.</summary>
public sealed record LoginRequest(string? UserName);

/// <summary>Login response: the JWT the client sends in the Authorization header from now on.</summary>
public sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt, string UserName);

/// <summary>The logged-in user, as seen by the server.</summary>
public sealed record CurrentUserResponse(string UserName, int BookmarkCount);

/// <summary>
/// /api/auth: login, logout and "who am I".
/// </summary>
public static class AuthEndpoints
{
    private const int MaxUserNameLength = 50;

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/login", Login)
            .AllowAnonymous()
            .WithSummary("Logs in, creates a session and returns a JWT.");

        var authenticated = group.MapGroup("").RequireUserSession();

        authenticated.MapPost("/logout", Logout)
            .WithSummary("Ends the session; its bookmarks are discarded.");

        authenticated.MapGet("/me", Me)
            .WithSummary("Returns the logged-in user. Lets the client check a stored token is still valid.");

        return app;
    }

    private static IResult Login(LoginRequest request, ISessionStore sessions, TokenService tokens)
    {
        var userName = request.UserName?.Trim();
        if (string.IsNullOrEmpty(userName) || userName.Length > MaxUserNameLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(LoginRequest.UserName)] = [$"User name is required and must be at most {MaxUserNameLength} characters."],
            });
        }

        // Every login starts a fresh session; its id goes into the token's "sid" claim.
        var session = sessions.Create(userName);
        var token = tokens.CreateToken(userName, session.Id);

        return Results.Ok(new LoginResponse(token.Token, token.ExpiresAt, userName));
    }

    private static IResult Logout(HttpContext httpContext, ISessionStore sessions)
    {
        // The JWT itself stays valid until it expires, but without its session it is refused,
        // so logging out effectively revokes it.
        sessions.Remove(httpContext.GetUserSession().Id);
        return Results.NoContent();
    }

    private static IResult Me(HttpContext httpContext)
    {
        var session = httpContext.GetUserSession();
        return Results.Ok(new CurrentUserResponse(session.UserName, session.BookmarkCount));
    }
}
