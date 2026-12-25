using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace GitHubSearch.Api.Sessions;

/// <summary>
/// Custom session store that keeps sessions in process memory.
/// Sessions expire after <see cref="SessionOptions.IdleTimeoutMinutes"/> without use.
/// Data is lost when the process restarts, which is fine for this demo.
/// </summary>
public sealed class InMemorySessionStore(IOptions<SessionOptions> options, TimeProvider timeProvider) : ISessionStore
{
    private readonly ConcurrentDictionary<string, UserSession> _sessions = new(StringComparer.Ordinal);
    private readonly TimeSpan _idleTimeout = TimeSpan.FromMinutes(options.Value.IdleTimeoutMinutes);

    public UserSession Create(string userName)
    {
        var session = new UserSession(NewSessionId(), userName, timeProvider.GetUtcNow());
        _sessions[session.Id] = session;
        return session;
    }

    public bool TryGet(string sessionId, [NotNullWhen(true)] out UserSession? session)
    {
        var now = timeProvider.GetUtcNow();

        if (_sessions.TryGetValue(sessionId, out session))
        {
            if (!IsExpired(session, now))
            {
                session.Touch(now);
                return true;
            }

            // Expired but not cleaned up yet: drop it now.
            _sessions.TryRemove(sessionId, out _);
        }

        session = null;
        return false;
    }

    public bool Remove(string sessionId) => _sessions.TryRemove(sessionId, out _);

    public int RemoveExpired()
    {
        var now = timeProvider.GetUtcNow();
        var removed = 0;

        foreach (var (id, session) in _sessions)
        {
            if (IsExpired(session, now) && _sessions.TryRemove(id, out _))
            {
                removed++;
            }
        }

        return removed;
    }

    private bool IsExpired(UserSession session, DateTimeOffset now) => now - session.LastAccessedAt > _idleTimeout;

    /// <summary>256 random bits, URL-safe Base64 encoded.</summary>
    private static string NewSessionId() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
