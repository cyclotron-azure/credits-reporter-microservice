using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace Credits.Reporter.Infrastructure.Authentication;

/// <summary>
/// Service for generating JWT tokens locally without external dependencies.
/// Useful for development, testing, and isolated environments.
/// </summary>
public interface ITokenGeneratorService
{
    /// <summary>
    /// Generate a JWT token with the specified claims.
    /// </summary>
    /// <param name="tenantId">The tenant ID to include in claims.</param>
    /// <param name="subject">Optional subject claim (user identifier).</param>
    /// <param name="additionalClaims">Optional additional claims to include.</param>
    /// <returns>A signed JWT token string.</returns>
    string GenerateToken(string tenantId, string? subject = null, Dictionary<string, object>? additionalClaims = null);
}

/// <summary>
/// Default implementation of JWT token generation using HS256 symmetric key.
/// </summary>
public class JwtTokenGeneratorService : ITokenGeneratorService
{
    private readonly LocalJwtConfiguration _config;
    private readonly ILogger<JwtTokenGeneratorService> _logger;

    public JwtTokenGeneratorService(LocalJwtConfiguration config, ILogger<JwtTokenGeneratorService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public string GenerateToken(string tenantId, string? subject = null, Dictionary<string, object>? additionalClaims = null)
    {
        try
        {
            // Create the signing key from the secret
            var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_config.SecretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            // Build claims
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, subject ?? $"user-{Guid.NewGuid()}"),
                new("tenant_id", tenantId),
                new("sub", subject ?? $"user-{Guid.NewGuid()}"),
            };

            // Add additional claims if provided
            if (additionalClaims != null)
            {
                foreach (var (claimKey, value) in additionalClaims)
                {
                    claims.Add(new Claim(claimKey, value?.ToString() ?? string.Empty));
                }
            }

            // Create the token
            var token = new JwtSecurityToken(
                issuer: _config.Issuer,
                audience: _config.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_config.ExpirationMinutes),
                signingCredentials: credentials
            );

            var handler = new JwtSecurityTokenHandler();
            var tokenString = handler.WriteToken(token);

            _logger.LogInformation(
                "JWT token generated for tenant: {TenantId}, expires in {ExpirationMinutes} minutes",
                tenantId,
                _config.ExpirationMinutes
            );

            return tokenString;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate JWT token for tenant: {TenantId}", tenantId);
            throw;
        }
    }
}
