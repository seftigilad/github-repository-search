using System.ComponentModel.DataAnnotations;

namespace GitHubSearch.Api.Auth;

/// <summary>
/// JWT settings, bound from the "Jwt" configuration section.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Who issues the token (this API).</summary>
    [Required]
    public string Issuer { get; init; } = string.Empty;

    /// <summary>Who the token is meant for (the Angular client).</summary>
    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>
    /// Symmetric key used to sign tokens (HMAC-SHA256).
    /// It must be at least 32 characters (256 bits). Never commit a real key:
    /// set it through user-secrets or the <c>Jwt__SigningKey</c> environment variable.
    /// </summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    /// <summary>How long an issued token stays valid.</summary>
    [Range(1, 24 * 60)]
    public int ExpiryMinutes { get; init; } = 60;
}
