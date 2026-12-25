using System.Text.Json;
using GitHubSearch.Api.Sessions;
using Microsoft.Extensions.Options;

namespace GitHubSearch.Api.Tests;

public class InMemorySessionStoreTests
{
    private readonly ManualTimeProvider _clock = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    private readonly InMemorySessionStore _store;

    public InMemorySessionStoreTests()
    {
        _store = new InMemorySessionStore(Options.Create(new SessionOptions { IdleTimeoutMinutes = 30 }), _clock);
    }

    [Fact]
    public void Create_ReturnsSessionThatCanBeFound()
    {
        var session = _store.Create("alice");

        Assert.True(_store.TryGet(session.Id, out var found));
        Assert.Same(session, found);
        Assert.Equal("alice", found.UserName);
    }

    [Fact]
    public void Create_GivesEachSessionAUniqueId()
    {
        Assert.NotEqual(_store.Create("alice").Id, _store.Create("alice").Id);
    }

    [Fact]
    public void TryGet_FailsAfterIdleTimeout()
    {
        var session = _store.Create("alice");

        _clock.Advance(TimeSpan.FromMinutes(31));

        Assert.False(_store.TryGet(session.Id, out _));
    }

    [Fact]
    public void TryGet_RenewsTheIdleTimeout()
    {
        var session = _store.Create("alice");

        _clock.Advance(TimeSpan.FromMinutes(20));
        Assert.True(_store.TryGet(session.Id, out _)); // Touches the session.
        _clock.Advance(TimeSpan.FromMinutes(20));     // 40 min since creation, 20 since last use.

        Assert.True(_store.TryGet(session.Id, out _));
    }

    [Fact]
    public void Remove_EndsTheSession()
    {
        var session = _store.Create("alice");

        Assert.True(_store.Remove(session.Id));
        Assert.False(_store.TryGet(session.Id, out _));
    }

    [Fact]
    public void RemoveExpired_RemovesOnlyExpiredSessions()
    {
        var old = _store.Create("old");
        _clock.Advance(TimeSpan.FromMinutes(20));
        var recent = _store.Create("recent");
        _clock.Advance(TimeSpan.FromMinutes(15)); // old: 35 min idle, recent: 15 min idle.

        Assert.Equal(1, _store.RemoveExpired());
        Assert.False(_store.TryGet(old.Id, out _));
        Assert.True(_store.TryGet(recent.Id, out _));
    }

    [Fact]
    public void Bookmarks_AreIdempotentAndListedNewestFirst()
    {
        var session = _store.Create("alice");
        var repoA = JsonDocument.Parse("""{ "id": 1, "name": "a" }""").RootElement;
        var repoB = JsonDocument.Parse("""{ "id": 2, "name": "b" }""").RootElement;

        Assert.True(session.AddBookmark(1, repoA, _clock.GetUtcNow()).Created);
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(session.AddBookmark(2, repoB, _clock.GetUtcNow()).Created);
        Assert.False(session.AddBookmark(1, repoA, _clock.GetUtcNow()).Created);

        Assert.Equal([2L, 1L], session.GetBookmarks().Select(b => b.Id));
        Assert.True(session.RemoveBookmark(1));
        Assert.False(session.RemoveBookmark(1));
        Assert.Equal(1, session.BookmarkCount);
    }
}
