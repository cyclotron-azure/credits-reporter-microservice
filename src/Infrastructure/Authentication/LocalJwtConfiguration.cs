namespace Credits.Reporter.Infrastructure.Authentication;

/// <summary>
/// Configuration for local JWT token generation and validation.
/// Uses symmetric key (HS256) for development and testing scenarios.
/// </summary>
public class LocalJwtConfiguration
{
    /// <summary>
    /// Secret key used for signing JWT tokens (minimum 32 characters for HS256).
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Issuer of the JWT token (should match what's in the token).
    /// </summary>
    public string Issuer { get; set; } = "credits-reporter-local";

    /// <summary>
    /// Audience for the JWT token (should match what's expected by the API).
    /// </summary>
    public string Audience { get; set; } = "credits-reporter-api";

    /// <summary>
    /// Token expiration time in minutes.
    /// </summary>
    public int ExpirationMinutes { get; set; } = 60;

    /// <summary>
    /// Validate the configuration.
    /// </summary>
    /// <returns>Collection of validation errors, empty if valid.</returns>
    public IEnumerable<string> Validate()
    {
        if (string.IsNullOrWhiteSpace(SecretKey))
            yield return "LocalJwtConfiguration: SecretKey is required and cannot be empty.";

        if (SecretKey.Length < 32)
            yield return "LocalJwtConfiguration: SecretKey must be at least 32 characters for HS256.";

        if (string.IsNullOrWhiteSpace(Issuer))
            yield return "LocalJwtConfiguration: Issuer is required.";

        if (string.IsNullOrWhiteSpace(Audience))
            yield return "LocalJwtConfiguration: Audience is required.";

        if (ExpirationMinutes <= 0)
            yield return "LocalJwtConfiguration: ExpirationMinutes must be greater than 0.";
    }
}
