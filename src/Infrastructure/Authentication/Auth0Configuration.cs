using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Credits.Reporter.Infrastructure.Authentication;

/// <summary>
/// Auth0 configuration for JWT validation.
/// Manages JWKS (JSON Web Key Set) retrieval with caching and resilience.
/// </summary>
public class Auth0Configuration
{
    public string? Domain { get; set; }
    public string? ClientId { get; set; }
    public string? Audience { get; set; }
    
    /// <summary>
    /// Validates the configuration.
    /// </summary>
    public IEnumerable<string> Validate()
    {
        var errors = new List<string>();
        
        if (string.IsNullOrWhiteSpace(Domain))
            errors.Add("Auth0 Domain is required");
        
        if (string.IsNullOrWhiteSpace(ClientId))
            errors.Add("Auth0 ClientId is required");
        
        if (string.IsNullOrWhiteSpace(Audience))
            errors.Add("Auth0 Audience is required");
        
        return errors;
    }
}

/// <summary>
/// Service for retrieving and caching Auth0 JWKS.
/// Implements resilience strategies for JWKS endpoint access.
/// </summary>
public class Auth0JwksService
{
    private readonly IConfigurationManager<OpenIdConnectConfiguration> _configurationManager;
    private readonly ILogger<Auth0JwksService> _logger;
    
    public Auth0JwksService(
        IConfigurationManager<OpenIdConnectConfiguration> configurationManager,
        ILogger<Auth0JwksService> logger)
    {
        _configurationManager = configurationManager ?? throw new ArgumentNullException(nameof(configurationManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    
    /// <summary>
    /// Retrieves signing keys from Auth0 with caching.
    /// </summary>
    public async Task<IEnumerable<SecurityKey>> GetSigningKeysAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var config = await _configurationManager.GetConfigurationAsync(cancellationToken);
            _logger.LogDebug("Retrieved Auth0 JWKS configuration with {KeyCount} keys", config.SigningKeys.Count);
            return config.SigningKeys;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve Auth0 JWKS");
            throw;
        }
    }
}
