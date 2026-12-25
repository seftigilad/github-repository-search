using System.ComponentModel.DataAnnotations;

namespace GitHubSearch.Api.Sessions;

/// <summary>
/// Session settings, bound from the "Session" configuration section.
/// </summary>
public sealed class SessionOptions
{
    public const string SectionName = "Session";

    /// <summary>A session that is not used for this long is discarded.</summary>
    [Range(1, 7 * 24 * 60)]
    public int IdleTimeoutMinutes { get; init; } = 60;

    /// <summary>How often the background job removes expired sessions.</summary>
    [Range(1, 24 * 60)]
    public int CleanupIntervalMinutes { get; init; } = 5;
}
