using Credits.Reporter.Application.Reports;
using Credits.Reporter.Application.Transactions;
using Credits.Reporter.Domain;
using Credits.Reporter.Infrastructure.Authentication;
using Credits.Reporter.Infrastructure.Observability;
using Credits.Reporter.Infrastructure.Persistence;
using Credits.Reporter.Infrastructure.Resilience;
// Note: Kusto packages commented out - no .NET 8 compatible version available
// using Kusto.Data;
// using Kusto.Ingest;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Credits.Reporter.Api;

/// <summary>
/// Dependency injection configuration for the Credits Reporter microservice.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCreditsReporterServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add MediatR for CQRS
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<CreateTransactionCommand>());
        
        // Cosmos DB setup
        var cosmosConnectionString = configuration["CosmosDb:ConnectionString"];
        var cosmosDatabaseName = configuration["CosmosDb:DatabaseName"];
        var cosmosContainerName = configuration["CosmosDb:ContainerName"];
        
        if (string.IsNullOrEmpty(cosmosConnectionString))
            throw new InvalidOperationException("CosmosDb:ConnectionString is not configured");
        
        var cosmosClient = new Microsoft.Azure.Cosmos.CosmosClient(cosmosConnectionString);
        var cosmosContainer = cosmosClient
            .GetDatabase(cosmosDatabaseName)
            .GetContainer(cosmosContainerName);
        
        services.AddSingleton(cosmosContainer);
        services.AddScoped<IUsageTransactionRepository, CosmosDbTransactionRepository>();
        
        // Azure Data Explorer (Kusto) setup - DISABLED (no .NET 8 compatible SDK available)
        // To enable: upgrade to .NET 9 and uncomment Kusto packages in .csproj
        /*
        var adxConnectionString = configuration["ADX:ConnectionString"];
        var adxDatabase = configuration["ADX:DatabaseName"];
        
        if (!string.IsNullOrEmpty(adxConnectionString))
        {
            var kustoConnectionStringBuilder = new KustoConnectionStringBuilder(adxConnectionString)
                .WithAadApplicationKeyAuthentication(
                    applicationClientId: configuration["ADX:ClientId"],
                    applicationKey: configuration["ADX:ClientSecret"],
                    authority: configuration["ADX:TenantId"]);
            
            var kustoIngestClient = KustoIngestFactory.CreateDirectIngestClient(kustoConnectionStringBuilder);
            services.AddSingleton(kustoIngestClient);
            services.AddScoped<IObservabilityService>(sp =>
                new AdxObservabilityService(
                    sp.GetRequiredService<IKustoIngestClient>(),
                    adxDatabase,
                    sp.GetRequiredService<ILogger<AdxObservabilityService>>()));
        }
        else
        */
        {
            // No-op implementation - ADX telemetry disabled (requires .NET 9)
            services.AddScoped<IObservabilityService, NoOpObservabilityService>();
        }
        
        // Local JWT configuration
        var jwtConfig = new LocalJwtConfiguration
        {
            SecretKey = configuration["Jwt:SecretKey"] ?? throw new InvalidOperationException("Jwt:SecretKey is not configured"),
            Issuer = configuration["Jwt:Issuer"] ?? "credits-reporter-local",
            Audience = configuration["Jwt:Audience"] ?? "credits-reporter-api",
            ExpirationMinutes = int.TryParse(configuration["Jwt:ExpirationMinutes"], out var exp) ? exp : 60
        };
        
        var validationErrors = jwtConfig.Validate().ToList();
        if (validationErrors.Any())
            throw new InvalidOperationException($"JWT configuration invalid: {string.Join("; ", validationErrors)}");
        
        services.AddSingleton(jwtConfig);
        services.AddScoped<ITokenGeneratorService, JwtTokenGeneratorService>();
        
        // Configure JWT Bearer authentication with symmetric key
        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwtConfig.SecretKey));
        
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidIssuer = jwtConfig.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtConfig.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(10)
            };
        });
        
        // Add authorization
        services.AddAuthorization();
        
        return services;
    }
}

/// <summary>
/// No-op implementation of IObservabilityService when ADX is not configured.
/// </summary>
public class NoOpObservabilityService : IObservabilityService
{
    private readonly ILogger<NoOpObservabilityService> _logger;
    
    public NoOpObservabilityService(ILogger<NoOpObservabilityService> logger)
    {
        _logger = logger;
    }
    
    public Task LogTransactionAsync(UsageTransaction transaction, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("ADX not configured; skipping transaction logging");
        return Task.CompletedTask;
    }
    
    public Task LogEventAsync(string eventName, Dictionary<string, string> properties, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("ADX not configured; skipping event logging");
        return Task.CompletedTask;
    }
}
