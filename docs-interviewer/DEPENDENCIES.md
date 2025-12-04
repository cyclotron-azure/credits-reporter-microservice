# Credits Reporter - Dependencies Reference

## NuGet Packages by Layer

### API Layer (`Credits.Reporter.Api.csproj`)

#### Core ASP.NET
- `Microsoft.AspNetCore.OpenApi` v8.0.0 - OpenAPI 3.0 support
- `Swashbuckle.AspNetCore` v6.4.6 - Swagger/OpenAPI documentation

#### Authentication
- `Microsoft.AspNetCore.Authentication.JwtBearer` v8.0.0 - JWT Bearer scheme
- `Microsoft.IdentityModel.Protocols.OpenIdConnect` v7.0.3 - OpenID Connect protocol

#### CQRS
- `MediatR` v12.1.1 - In-process mediator pattern
- `MediatR.Extensions.Microsoft.DependencyInjection` v11.1.0 - DI extension

#### Azure Services
- `Microsoft.Azure.Cosmos` v3.35.4 - Cosmos DB SDK
- `Kusto.Data` v12.0.0 - ADX connection & operations
- `Kusto.Ingest` v12.0.0 - ADX data ingestion

#### Resilience
- `Polly` v8.2.0 - Retry + circuit breaker policies
- `Polly.Extensions.Http` v3.0.0 - HTTP-specific policies (optional extension)

#### Observability
- `OpenTelemetry` v1.7.0 - Core SDK
- `OpenTelemetry.Exporter.OpenTelemetryProtocol` v1.7.0 - OTLP exporter
- `OpenTelemetry.Instrumentation.AspNetCore` v1.7.0 - HTTP instrumentation
- `OpenTelemetry.Instrumentation.Http` v1.7.0 - HttpClient instrumentation
- `OpenTelemetry.Extensions.Hosting` v1.7.0 - Hosting integration

### Application Layer (`Credits.Reporter.Application.csproj`)

- `Microsoft.Extensions.Logging.Abstractions` v8.0.0 - Logging abstractions
- `MediatR` v12.1.1 - Request/response mediation

### Domain Layer (`Credits.Reporter.Domain.csproj`)

- (No external dependencies; only abstractions and entities)

### Infrastructure Layer (`Credits.Reporter.Infrastructure.csproj`)

- `Microsoft.Azure.Cosmos` v3.35.4
- `Kusto.Data` v12.0.0
- `Kusto.Ingest` v12.0.0
- `Polly` v8.2.0
- `Microsoft.AspNetCore.Authentication.JwtBearer` v8.0.0
- `Microsoft.IdentityModel.Protocols.OpenIdConnect` v7.0.3
- `Microsoft.Extensions.Logging.Abstractions` v8.0.0
- `Azure.Data.Tables` v12.8.0 - (Optional for future table storage scenarios)

### Test Layer (`Credits.Reporter.Tests.csproj`)

- `xunit` v2.6.3 - Unit testing framework
- `xunit.runner.visualstudio` v2.5.3 - Test runner for Visual Studio
- `Microsoft.NET.Test.Sdk` v17.8.2 - Test SDK
- `Moq` v4.20.70 - Mocking library
- `Microsoft.Extensions.Logging` v8.0.0 - Logging for tests

---

## Implicit Dependencies (Transitive)

These are pulled in automatically by the packages above:

- `System.Text.Json` - JSON serialization
- `System.Net.Http` - HTTP client infrastructure
- `Microsoft.IdentityModel.Tokens` - JWT token handling
- `Microsoft.IdentityModel.JsonWebTokens` - JWT parsing
- `Azure.Core` - Azure SDK common types
- `System.Net.Http.WinHttpHandler` (Windows only)
- Various `System.Runtime.InteropServices.*` packages

---

## Restore Commands

### All Projects
```bash
cd Credits.Reporter
dotnet restore
```

### Individual Projects
```bash
dotnet restore src/Api/Credits.Reporter.Api.csproj
dotnet restore src/Application/Credits.Reporter.Application.csproj
dotnet restore src/Domain/Credits.Reporter.Domain.csproj
dotnet restore src/Infrastructure/Credits.Reporter.Infrastructure.csproj
dotnet restore tests/Credits.Reporter.Tests/Credits.Reporter.Tests.csproj
```

### Build All
```bash
dotnet build
```

### Test
```bash
dotnet test tests/Credits.Reporter.Tests/Credits.Reporter.Tests.csproj
```

---

## Version Information

- **.NET Target**: net8.0
- **C# Language Version**: Latest (via `ImplicitUsings` and `Nullable`)
- **Package Management**: NuGet (Visual Studio, dotnet CLI)

---

## Azure SDK Best Practices Applied

✅ **Managed Identity Ready** - Auth0 and Azure services configured for credential rotation  
✅ **Async/Await Throughout** - All I/O operations use async patterns  
✅ **Connection Pooling** - Cosmos DB and Kusto clients reused as singletons  
✅ **Timeout Configuration** - All external calls have explicit timeouts  
✅ **Retry Logic** - Polly policies for transient failure handling  
✅ **Error Handling** - Comprehensive exception handling with logging  

---

## Updating Packages

Check for updates:
```bash
dotnet outdated  # Requires "dotnet add package dotnet-outdated-tool"
```

Update specific package:
```bash
dotnet package update Microsoft.Azure.Cosmos --version 3.35.4
```

Update all packages:
```bash
dotnet list package --outdated
# Then manually update in .csproj files
```

---

## Known Version Constraints

- **OpenTelemetry**: v1.7.0 ensures compatibility across all instrumentation packages
- **MediatR**: v12.1.1 includes modern generic constraints
- **Polly**: v8.2.0 includes async policy composition
- **Kusto SDK**: v12.0.0 requires .NET 6+

---

**Last Updated**: December 4, 2024  
**Framework**: .NET 8.0  
**Package Source**: https://www.nuget.org
