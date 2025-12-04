# Local JWT Authentication Guide

## Overview

The Credits Reporter microservice now uses **local JWT authentication** instead of Auth0. This means:
- No external identity provider required
- Tokens are generated locally using a symmetric key (HS256)
- Perfect for development, testing, and isolated environments
- Still production-grade security for internal deployments

## Quick Start

### 1. Generate a Secret Key

Choose one method:

**Linux/Mac:**
```bash
openssl rand -base64 32
```

**Windows (PowerShell):**
```powershell
[Convert]::ToBase64String([System.Text.Encoding]::UTF8.GetBytes((New-Guid).ToString())) | Select-Object -First 32
```

**Simple Passphrase:**
```
your-secret-key-min-32-characters-long!
```

### 2. Configure Environment Variables

Copy `.env.example` to `.env` and update:

```dotenv
JWT_SECRET_KEY=<your-generated-secret-key>
JWT_ISSUER=credits-reporter-local
JWT_AUDIENCE=credits-reporter-api
JWT_EXPIRATION_MINUTES=60
```

### 3. Generate a Token

Start the service:
```bash
dotnet run --project src/Api/
```

Generate a token:
```bash
curl -X POST http://localhost:8080/api/v1/auth/token \
  -H "Content-Type: application/json" \
  -d '{
    "tenantId": "tenant-123",
    "subject": "user-456"
  }'
```

Response:
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

### 4. Use the Token

Add token to Authorization header:
```bash
TOKEN="eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."

# Create a transaction
curl -X POST http://localhost:8080/api/v1/transactions \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "tenantId": "tenant-123",
    "credits": 100,
    "operation": "API_CALL"
  }'

# Get daily report
curl -X GET "http://localhost:8080/api/v1/reports/daily?tenantId=tenant-123&date=2024-12-04" \
  -H "Authorization: Bearer $TOKEN"
```

## Token Endpoint

### POST /api/v1/auth/token

Generate JWT tokens for API access.

**Request:**
```json
{
  "tenantId": "tenant-123",
  "subject": "user-456",
  "additionalClaims": {
    "role": "admin",
    "email": "user@example.com"
  }
}
```

**Parameters:**
- `tenantId` (required): Tenant identifier to include in token
- `subject` (optional): User identifier; auto-generated if omitted
- `additionalClaims` (optional): Custom claims to include in token

**Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

## Token Structure

Generated tokens include standard JWT claims plus custom claims:

```json
{
  "alg": "HS256",
  "typ": "JWT"
}
{
  "sub": "user-456",
  "nameid": "user-456",
  "tenant_id": "tenant-123",
  "role": "admin",
  "email": "user@example.com",
  "iss": "credits-reporter-local",
  "aud": "credits-reporter-api",
  "exp": 1733341845,
  "iat": 1733338245
}
```

## Configuration Details

### Environment Variables

| Variable | Default | Description |
|----------|---------|-------------|
| `JWT_SECRET_KEY` | (required) | Symmetric key for signing tokens (min 32 chars) |
| `JWT_ISSUER` | `credits-reporter-local` | Token issuer claim |
| `JWT_AUDIENCE` | `credits-reporter-api` | Token audience claim |
| `JWT_EXPIRATION_MINUTES` | `60` | Token lifetime in minutes |

### Code Configuration

Location: `src/Infrastructure/Authentication/LocalJwtConfiguration.cs`

```csharp
public class LocalJwtConfiguration
{
    public string SecretKey { get; set; }           // Signing key
    public string Issuer { get; set; }              // Token issuer
    public string Audience { get; set; }            // Token audience
    public int ExpirationMinutes { get; set; }      // Token lifetime
}
```

### Token Generator Service

Location: `src/Infrastructure/Authentication/JwtTokenGeneratorService.cs`

Implements `ITokenGeneratorService` for generating and signing JWT tokens.

## Docker Usage

### Using docker-compose

```bash
cd deploy/docker
docker-compose up -d
```

This will start:
- API on `http://localhost:8080`
- OpenTelemetry Collector on `localhost:4317`

Tokens are generated the same way:
```bash
curl -X POST http://localhost:8080/api/v1/auth/token \
  -H "Content-Type: application/json" \
  -d '{"tenantId":"tenant-123"}'
```

## Deployment Considerations

### Development & Testing
✅ Local auth works great - no external dependencies

### Production
**For production environments**, consider:
1. **Store secret key in Azure Key Vault** instead of `.env`
2. **Rotate secret keys periodically** - implement key versioning
3. **Use HTTPS only** - tokens should never travel over HTTP
4. **Monitor token usage** - log token generation and validation attempts
5. **Implement token revocation** - maintain a denylist if needed
6. **Consider asymmetric keys** - use RS256 instead of HS256 if you have multiple services that need to validate tokens

### Switching to External Identity Provider

If you want to migrate to Auth0 or another provider later:

1. Update `ServiceCollectionExtensions.cs` to use asymmetric key validation
2. Configure JWKS endpoint in JWT Bearer options
3. Implement key caching for JWKS endpoint
4. Update `.env` with external provider configuration

## Security Best Practices

1. **Keep secret key secure**
   - Never commit `.env` to version control
   - Use Azure Key Vault for production
   - Rotate regularly

2. **Token expiration**
   - Default is 60 minutes - adjust based on use case
   - Shorter expiration = more security, more token refreshes
   - Consider refresh tokens for long-lived sessions

3. **HTTPS only**
   - Always use HTTPS in production
   - Tokens are base64-encoded, not encrypted
   - HTTPS provides transport security

4. **Validate claims**
   - The API validates issuer, audience, signature, and expiration
   - Custom claims are not validated by default
   - Add additional claim validation in your business logic if needed

5. **Log token activity**
   - Structure logs include correlation IDs
   - Monitor failed validations
   - Alert on suspicious patterns

## Testing with cURL

### Generate token for testing
```bash
#!/bin/bash

# Configuration
API_URL="http://localhost:8080"
TENANT_ID="test-tenant"

# Generate token
TOKEN=$(curl -s -X POST "$API_URL/api/v1/auth/token" \
  -H "Content-Type: application/json" \
  -d "{\"tenantId\":\"$TENANT_ID\"}" | jq -r '.token')

echo "Generated token: $TOKEN"

# Test transaction endpoint
curl -X POST "$API_URL/api/v1/transactions" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "tenantId": "'"$TENANT_ID"'",
    "credits": 100,
    "operation": "TEST_OPERATION"
  }'
```

## Migration from Auth0

If you were using Auth0 before:

### Changes Made
- Removed: `Auth0Configuration.cs`, `Auth0JwksService.cs`
- Added: `LocalJwtConfiguration.cs`, `JwtTokenGeneratorService.cs`, `TokenGeneratorController.cs`
- Updated: `ServiceCollectionExtensions.cs` - now uses symmetric key validation
- Updated: `.env.example` - JWT configuration instead of Auth0

### Environment Variables Changed

**Before (Auth0):**
```dotenv
AUTH0_DOMAIN=your-tenant.auth0.com
AUTH0_CLIENT_ID=...
AUTH0_AUDIENCE=...
```

**Now (Local):**
```dotenv
JWT_SECRET_KEY=...
JWT_ISSUER=...
JWT_AUDIENCE=...
JWT_EXPIRATION_MINUTES=60
```

### Breaking Changes
- Token generation endpoint moved from Auth0 dashboard to `/api/v1/auth/token`
- Token format unchanged (still JWT), but issued locally
- All protected endpoints still use Bearer token in Authorization header

## Troubleshooting

### Invalid Secret Key Length
```
Error: JWT configuration invalid: LocalJwtConfiguration: SecretKey must be at least 32 characters for HS256.
```
**Solution:** Generate a new secret key using `openssl rand -base64 32`

### 401 Unauthorized on protected endpoints
```
Check:
1. Token was generated from /api/v1/auth/token
2. Token is included in Authorization header: "Bearer <token>"
3. Token hasn't expired (default 60 minutes)
4. Secret key matches between token generation and validation
```

### Token validation failed: Invalid issuer
```
Error: SecurityTokenInvalidIssuerException: IDX10205: Issuer validation failed.
```
**Solution:** Ensure `JWT_ISSUER` in `.env` matches the issuer in the token

### Token validation failed: Invalid audience
```
Error: SecurityTokenInvalidAudienceException: IDX10208: Audience validation failed.
```
**Solution:** Ensure `JWT_AUDIENCE` in `.env` matches the audience in the token

## References

- [JSON Web Token (JWT)](https://tools.ietf.org/html/rfc7519)
- [ASP.NET Core JWT Bearer Documentation](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.authentication.jwtbearer)
- [HMAC SHA256 (HS256)](https://en.wikipedia.org/wiki/HMAC)
- [Secret Key Generation Best Practices](https://cheatsheetseries.owasp.org/cheatsheets/Cryptographic_Storage_Cheat_Sheet.html)
