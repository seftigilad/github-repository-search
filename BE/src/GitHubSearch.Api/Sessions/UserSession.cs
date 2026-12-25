using System.Collections.Concurrent;
using System.Text.Json;

namespace GitHubSearch.Api.Sessions;

/// <summary>A bookmarked repository: the full GitHub search result item, stored as received.</summary>
public sealed record Bookmark(long Id, DateTimeOffset BookmarkedAt, JsonElement Repository);

/// <summary>
/// The server-side state of one logged-in user (our custom session).
/// A session is created at login and its id travels inside the user's JWT ("sid" claim).
/// It is thread-safe, because one user can send several requests at the same time.
/// </summary>
public sealed class UserSession(string id, string userName, DateTimeOffset createdAt)
{
    // Keyed by GitHub repository id, so bookmarking the same repository twice keeps one entry.
    private readonly ConcurrentDictionary<long, Bookmark> _bookmarks = new();
    private long _lastAccessedTicks = createdAt.UtcTicks;

    public string Id { get; } = id;
    public string UserName { get; } = userName;
    public DateTimeOffset CreatedAt { get; } = createdAt;

    /// <summary>Last time a request used this session; drives the idle timeout.</summary>
    public DateTimeOffset LastAccessedAt => new(Interlocked.Read(ref _lastAccessedTicks), TimeSpan.Zero);

    /// <summary>Marks the session as used at <paramref name="now"/> (sliding expiration).</summary>
    internal void Touch(DateTimeOffset now) => Interlocked.Exchange(ref _lastAccessedTicks, now.UtcTicks);

    /// <summary>
    /// Stores a repository and returns its bookmark. <c>Created</c> is <c>false</c> if it was
    /// already bookmarked, in which case the existing entry is kept and returned.
    /// </summary>
    public (Bookmark Bookmark, bool Created) AddBookmark(long repositoryId, JsonElement repository, DateTimeOffset now)
    {
        // Clone so the element does not depend on the JsonDocument it was parsed from.
        var candidate = new Bookmark(repositoryId, now, repository.Clone());
        var stored = _bookmarks.GetOrAdd(repositoryId, candidate);
        return (stored, ReferenceEquals(stored, candidate));
    }

    /// <summary>True if the repository is already bookmarked.</summary>
    public bool HasBookmark(long repositoryId) => _bookmarks.ContainsKey(repositoryId);

    /// <summary>Removes a bookmark. Returns <c>false</c> if it did not exist.</summary>
    public bool RemoveBookmark(long repositoryId) => _bookmarks.TryRemove(repositoryId, out _);

    /// <summary>All bookmarks, newest first.</summary>
    public IReadOnlyList<Bookmark> GetBookmarks() =>
        _bookmarks.Values.OrderByDescending(b => b.BookmarkedAt).ToList();

    public int BookmarkCount => _bookmarks.Count;
}
