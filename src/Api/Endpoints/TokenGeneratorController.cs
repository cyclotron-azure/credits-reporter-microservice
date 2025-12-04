using Credits.Reporter.Infrastructure.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Credits.Reporter.Api.Endpoints;

/// <summary>
/// Token generation endpoint for local JWT authentication.
/// Allows clients to obtain JWT tokens for API access without external dependencies.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[Tags("Authentication")]
public class TokenGeneratorController : ControllerBase
{
    private readonly ITokenGeneratorService _tokenGenerator;
    private readonly ILogger<TokenGeneratorController> _logger;

    public TokenGeneratorController(ITokenGeneratorService tokenGenerator, ILogger<TokenGeneratorController> logger)
    {
        _tokenGenerator = tokenGenerator;
        _logger = logger;
    }

    /// <summary>
    /// Generate a JWT token for a tenant.
    /// </summary>
    /// <param name="request">Token request with tenant ID and optional subject.</param>
    /// <returns>JWT token string for use in Authorization header.</returns>
    /// <response code="200">Token successfully generated.</response>
    /// <response code="400">Invalid request (missing required fields).</response>
    [HttpPost("token")]
    [Microsoft.AspNetCore.Mvc.ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [Microsoft.AspNetCore.Mvc.ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult GetToken([FromBody] TokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.TenantId))
        {
            _logger.LogWarning("Token request missing tenantId");
            return BadRequest(new { error = "TenantId is required" });
        }

        try
        {
            var token = _tokenGenerator.GenerateToken(
                request.TenantId,
                request.Subject,
                request.AdditionalClaims
            );

            _logger.LogInformation("Token generated for tenant: {TenantId}", request.TenantId);

            return Ok(new TokenResponse { Token = token });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate token for tenant: {TenantId}", request.TenantId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Token generation failed" });
        }
    }
}

/// <summary>
/// Request model for token generation.
/// </summary>
public class TokenRequest
{
    /// <summary>
    /// Tenant ID to include in the token.
    /// </summary>
    public string TenantId { get; set; } = string.Empty;

    /// <summary>
    /// Optional subject/user identifier.
    /// If not provided, a unique identifier will be generated.
    /// </summary>
    public string? Subject { get; set; }

    /// <summary>
    /// Optional additional claims to include in the token.
    /// </summary>
    public Dictionary<string, object>? AdditionalClaims { get; set; }
}

/// <summary>
/// Response model for token generation.
/// </summary>
public class TokenResponse
{
    /// <summary>
    /// The JWT token to use in Authorization header: "Bearer {Token}"
    /// </summary>
    public string Token { get; set; } = string.Empty;
}
