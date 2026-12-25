using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace GitHubSearch.Api.GitHub;

public static class GitHubServiceExtensions
{
    /// <summary>Registers the typed GitHub HttpClient and its error handler.</summary>
    public static IServiceCollection AddGitHubClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<GitHubOptions>()
            .Bind(configuration.GetSection(GitHubOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // IHttpClientFactory manages connection pooling and DNS refresh for us.
        services.AddHttpClient<IGitHubClient, GitHubClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<GitHubOptions>>().Value;

            client.BaseAddress = new Uri(options.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");

            if (!string.IsNullOrWhiteSpace(options.Token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Token);
            }
        });

        services.AddExceptionHandler<GitHubExceptionHandler>();
        return services;
    }
}
