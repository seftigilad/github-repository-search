using System.ComponentModel.DataAnnotations;

namespace GitHubSearch.Api.GitHub;

/// <summary>
/// GitHub API settings, bound from the "GitHub" configuration section.
/// </summary>
public sealed class GitHubOptions
{
    public const string SectionName = "GitHub";

    [Required, Url]
    public string BaseUrl { get; init; } = "https://api.github.com/";

    /// <summary>GitHub rejects requests that have no User-Agent header.</summary>
    [Required]
    public string UserAgent { get; init; } = "GitHubSearch-Api";

    /// <summary>
    /// Optional personal access token. Without it GitHub allows about 10 searches a minute
    /// per IP address; with it, 30. Set it through user-secrets or <c>GitHub__Token</c>.
    /// </summary>
    public string? Token { get; init; }

    [Range(1, 120)]
    public int TimeoutSeconds { get; init; } = 15;
}
