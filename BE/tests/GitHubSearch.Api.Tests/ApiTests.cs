using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GitHubSearch.Api.Auth;
using GitHubSearch.Api.GitHub;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GitHubSearch.Api.Tests;

/// <summary>
/// End-to-end tests through the real HTTP pipeline (JWT, session filter, endpoints).
/// Only the GitHub client is replaced, so the tests do not call the internet.
/// </summary>
public class ApiTests(ApiTests.Factory factory) : IClassFixture<ApiTests.Factory>
{
    private static readonly JsonElement SampleRepo = JsonDocument.Parse("""
        { "id": 42, "name": "demo", "full_name": "octo/demo", "owner": { "login": "octo", "avatar_url": "https://example.com/a.png" } }
        """).RootElement;

    public sealed class Factory : WebApplicationFactory<Program>
    {
        public FakeGitHubClient GitHub { get; } = new();

        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IGitHubClient>();
                services.AddSingleton<IGitHubClient>(GitHub);
            });
    }

    public sealed class FakeGitHubClient : IGitHubClient
    {
        public Exception? ThrowOnSearch { get; set; }
        public string? LastQuery { get; private set; }

        public Task<RepositorySearchResult> SearchRepositoriesAsync(string query, int page, int perPage, CancellationToken cancellationToken)
        {
            LastQuery = query;
            if (ThrowOnSearch is not null) throw ThrowOnSearch;
            return Task.FromResult(new RepositorySearchResult(1, false, page, perPage, [SampleRepo]));
        }
    }

    private async Task<HttpClient> LoggedInClientAsync(string userName = "tester")
    {
        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { userName });
        login.EnsureSuccessStatusCode();
        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    [Fact]
    public async Task Search_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/repositories/search?q=angular");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithEmptyUserName_Returns400()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { userName = " " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Search_WithToken_ReturnsGitHubItemsUntouched()
    {
        var client = await LoggedInClientAsync();

        var response = await client.GetAsync("/api/repositories/search?q=angular&perPage=10");

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, json.GetProperty("totalCount").GetInt32());
        Assert.Equal(10, json.GetProperty("perPage").GetInt32());
        var item = json.GetProperty("items")[0];
        Assert.Equal("https://example.com/a.png", item.GetProperty("owner").GetProperty("avatar_url").GetString());
        Assert.Equal("angular", factory.GitHub.LastQuery);
    }

    [Fact]
    public async Task Search_WithoutKeyword_Returns400()
    {
        var client = await LoggedInClientAsync();

        var response = await client.GetAsync("/api/repositories/search?q=");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Search_WhenGitHubRateLimits_Returns429()
    {
        var client = await LoggedInClientAsync();
        factory.GitHub.ThrowOnSearch = new GitHubApiException(HttpStatusCode.Forbidden, "API rate limit exceeded", isRateLimited: true);

        try
        {
            var response = await client.GetAsync("/api/repositories/search?q=angular");

            Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("API rate limit exceeded", problem.GetProperty("detail").GetString());
        }
        finally
        {
            factory.GitHub.ThrowOnSearch = null;
        }
    }

    [Fact]
    public async Task Bookmarks_FullFlow_StoresEntireRepositoryInSession()
    {
        var client = await LoggedInClientAsync();

        var add = await client.PostAsJsonAsync("/api/bookmarks", SampleRepo);
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);

        var again = await client.PostAsJsonAsync("/api/bookmarks", SampleRepo);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode); // Idempotent.

        var list = await client.GetFromJsonAsync<JsonElement>("/api/bookmarks");
        Assert.Equal(1, list.GetArrayLength());
        var stored = list[0].GetProperty("repository");
        Assert.Equal("octo/demo", stored.GetProperty("full_name").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/bookmarks/42")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/api/bookmarks/42")).StatusCode);
    }

    [Fact]
    public async Task Bookmarks_AreSeparatePerSession()
    {
        var alice = await LoggedInClientAsync("alice");
        var bob = await LoggedInClientAsync("bob");

        await alice.PostAsJsonAsync("/api/bookmarks", SampleRepo);

        var bobs = await bob.GetFromJsonAsync<JsonElement>("/api/bookmarks");
        Assert.Equal(0, bobs.GetArrayLength());
    }

    [Fact]
    public async Task Bookmark_WithoutNumericId_Returns400()
    {
        var client = await LoggedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/bookmarks", new { name = "no id" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesTheToken()
    {
        var client = await LoggedInClientAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);

        var response = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
