using Credits.Reporter.Application.Reports;
using Credits.Reporter.Application.Transactions;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Credits.Reporter.Api.Endpoints;

/// <summary>
/// API endpoints for transaction ingestion and reporting.
/// Implements versioning via routing.
/// </summary>
public static class EndpointExtensions
{
    public static void MapCreditsReporterEndpoints(this WebApplication app)
    {
        var v1 = app.MapGroup("/api/v1")
            .WithName("Credits Reporter API v1")
            .WithOpenApi();
        
        // Transaction ingestion endpoint
        v1.MapPost("/transactions", CreateTransactionAsync)
            .WithName("Create Transaction")
            .WithOpenApi()
            .RequireAuthorization()
            .Produces<TransactionResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .WithSummary("Ingest a usage transaction")
            .WithDescription("Creates and persists a new usage transaction. Requires authentication.");
        
        // Daily report endpoint
        v1.MapGet("/reports/daily", GetDailyReportAsync)
            .WithName("Get Daily Report")
            .WithOpenApi()
            .RequireAuthorization()
            .Produces<DailyReportResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .WithSummary("Retrieve daily credit usage report")
            .WithDescription("Returns aggregated credit usage for a tenant on a specific UTC date.");
        
        // Health check endpoint (no auth required)
        v1.MapGet("/health", HealthAsync)
            .WithName("Health Check")
            .WithOpenApi()
            .Produces(StatusCodes.Status200OK)
            .WithSummary("Service health status")
            .ExcludeFromDescription();
    }
    
    /// <summary>
    /// POST /api/v1/transactions
    /// Creates a new usage transaction.
    /// </summary>
    private static async Task<Created<TransactionResponse>> CreateTransactionAsync(
        CreateTransactionRequest request,
        IMediator mediator,
        HttpContext httpContext,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("POST /transactions for tenant {TenantId}", request.TenantId);
        
        if (string.IsNullOrWhiteSpace(request.TenantId))
            throw new BadHttpRequestException("TenantId is required");
        
        var command = new CreateTransactionCommand
        {
            TenantId = request.TenantId,
            Credits = request.Credits,
            Operation = request.Operation,
            CorrelationId = request.CorrelationId ?? httpContext.TraceIdentifier
        };
        
        try
        {
            var response = await mediator.Send(command, cancellationToken);
            return TypedResults.Created($"/api/v1/transactions/{response.Id}", response);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Transaction validation failed for tenant {TenantId}", request.TenantId);
            throw new BadHttpRequestException(ex.Message);
        }
    }
    
    /// <summary>
    /// GET /api/v1/reports/daily?tenantId=&date=
    /// Retrieves daily credit aggregation for a tenant.
    /// </summary>
    private static async Task<Ok<DailyReportResponse>> GetDailyReportAsync(
        string tenantId,
        DateTime date,
        IMediator mediator,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("GET /reports/daily for tenant {TenantId} on {Date}", tenantId, date);
        
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new BadHttpRequestException("tenantId query parameter is required");
        
        var query = new GetDailyReportQuery
        {
            TenantId = tenantId,
            Date = date.Kind == DateTimeKind.Utc ? date : new DateTime(date.Ticks, DateTimeKind.Utc)
        };
        
        try
        {
            var response = await mediator.Send(query, cancellationToken);
            return TypedResults.Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to retrieve daily report for tenant {TenantId}", tenantId);
            throw;
        }
    }
    
    /// <summary>
    /// GET /api/v1/health
    /// Health check endpoint.
    /// </summary>
    private static IResult HealthAsync()
    {
        return TypedResults.Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
    }
}
