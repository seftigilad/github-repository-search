using System.Diagnostics.CodeAnalysis;

namespace GitHubSearch.Api.Sessions;

/// <summary>
/// Stores user sessions. Hidden behind an interface so the in-memory store
/// can be swapped for a distributed one (e.g. Redis) without touching the endpoints.
/// </summary>
public interface ISessionStore
{
    /// <summary>Creates a new session with a fresh, unguessable id.</summary>
    UserSession Create(string userName);

    /// <summary>
    /// Finds a live session and renews its idle timeout.
    /// Returns <c>false</c> if it does not exist or has expired.
    /// </summary>
    bool TryGet(string sessionId, [NotNullWhen(true)] out UserSession? session);

    /// <summary>Ends a session (logout). Returns <c>false</c> if it did not exist.</summary>
    bool Remove(string sessionId);

    /// <summary>Deletes every expired session and returns how many were removed.</summary>
    int RemoveExpired();
}
