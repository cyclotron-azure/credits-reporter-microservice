# Interviewer Review Guide

## Project Completion Summary

This ASP.NET Core 8 microservice was successfully implemented with:
- ✅ Local JWT authentication (no external dependencies)
- ✅ Transaction ingestion and daily reporting
- ✅ Cosmos DB persistence with tenant isolation
- ✅ Polly resilience patterns
- ✅ OpenTelemetry observability
- ✅ Docker containerization
- ✅ Unit tests
- ✅ Complete documentation
- ⚠️ **3 intentional bugs for candidate to fix**

## IMPORTANT: Intentional Bugs

**See BUG_SOLUTIONS.md for complete details**

The codebase contains 3 intentional bugs that cause test failures:
1. **Missing UTC timestamp validation** (High severity)
2. **Missing negative credits validation** (High severity)
3. **Incorrect error message format** (Medium severity)

**Test Status**: 3 failing, 8 passing
**Expected Fix Time**: 20-30 minutes

The candidate should:
- Run `dotnet test` and see 3 failures
- Identify bugs from test output and code inspection
- Fix the bugs (uncomment validation code, fix error message)
- Verify all 11 tests pass

## What to Review

### 1. Architecture & Design
- **ADR-001-CQRS-Pattern.md** - Explains CQRS implementation with MediatR
- **Domain layer** - Check `src/Domain/` for entity design and validation
- **Partition key strategy** - Cosmos DB uses `/tenantId` for isolation

### 2. Authentication Implementation
- **LOCAL_AUTH_GUIDE.md** - Complete JWT implementation details
- **Migration from Auth0** - See `MIGRATION_SUMMARY.md`
- **Security considerations** - HS256 symmetric key, configurable expiration
- **Token generation endpoint** - POST /api/v1/auth/token (no auth required)

### 3. Build Issues & Resolution
- **BUILD_FIX_SUMMARY.md** - Complete history of package compatibility fixes
- **Key issue**: Kusto SDK 11.1+ requires .NET 9 (not .NET 8)
- **Resolution**: ADX telemetry disabled, using NoOp fallback
- **Package updates**: MediatR 12.4.1, OpenTelemetry 1.9.0 (security fix)

### 4. Code Quality
- **Test coverage**: 11 unit tests in `tests/Credits.Reporter.Tests/`
  - Daily aggregation logic
  - Negative credit handling
  - UTC timezone bucketing
  - Cross-tenant isolation
- **Error handling**: Comprehensive validation and exception handling
- **Logging**: Structured logging throughout with ILogger

### 5. Production Readiness
- **Resilience**: Polly retry + circuit breaker on external calls
- **Observability**: OpenTelemetry traces, metrics, and logs
- **Configuration**: Environment variables via .env
- **Docker**: Dockerfile and docker-compose.yml provided
- **Deployment**: Bicep templates in `deploy/bicep/`

## Implementation Notes

### Trade-offs Made

1. **ADX Telemetry Disabled**
   - Reason: Kusto SDK requires .NET 9, project targets .NET 8
   - Impact: No real-time analytics in ADX (can upgrade to .NET 9 later)
   - Mitigation: NoOp service logs warnings, OpenTelemetry still exports metrics

2. **Symmetric Key JWT (HS256)**
   - Reason: Simplifies local development, no external dependencies
   - Impact: Single shared secret (not suitable for multi-service scenarios)
   - Mitigation: Documented in LOCAL_AUTH_GUIDE.md with upgrade path to RS256

3. **MediatR for CQRS**
   - Reason: Industry standard, separates concerns, testable
   - Impact: Additional abstraction layer
   - Benefit: Clean command/query separation, easy to extend

### What Works Well

- ✅ Clean architecture with clear layer separation
- ✅ Comprehensive error handling and validation
- ✅ Strong typing and null safety (C# nullable reference types)
- ✅ Cross-tenant isolation enforced at data and API layers
- ✅ UTC timezone handling for consistent reporting
- ✅ Configurable via environment variables
- ✅ Ready for containerization and cloud deployment

### Known Limitations

1. **No ADX telemetry** (requires .NET 9 upgrade)
2. **Symmetric JWT** (consider RS256 for production multi-service scenarios)
3. **In-memory circuit breaker state** (doesn't survive restarts)
4. **Single-region Cosmos DB** (can enable multi-region writes)

## Verification Steps

See `VERIFICATION.md` for:
- Build verification: `dotnet build`
- Test execution: `dotnet test`
- API testing with curl commands
- Docker build verification

## Files Delivered

See `FILES_MANIFEST.md` for complete file listing:
- 35+ source files
- 11 unit tests
- Docker deployment files
- Bicep infrastructure templates
- 8 documentation files

## Build Status

**Current**: ✅ Build succeeded with 2 warnings (0 errors)
**Warnings**: NuGet version auto-resolution (safe, non-blocking)
**Platform**: .NET 8.0
**ADX Telemetry**: ⚠️ Disabled (requires .NET 9)

## Questions for Candidate

Suggested interview questions:
1. Why did you choose CQRS for this service?
2. How does the partition key strategy ensure tenant isolation?
3. What happens if Cosmos DB is temporarily unavailable?
4. How would you migrate from symmetric to asymmetric JWT signing?
5. What observability data is captured and why?
6. How would you enable ADX telemetry? (Answer: upgrade to .NET 9)
7. What testing strategy did you use and why?

## Next Steps for Production

If this were production-ready:
1. Upgrade to .NET 9 to enable ADX telemetry
2. Consider RS256 JWT with rotating keys
3. Add integration tests
4. Set up CI/CD pipelines
5. Configure multi-region Cosmos DB
6. Add rate limiting
7. Implement API versioning strategy
8. Set up distributed tracing with Application Insights
