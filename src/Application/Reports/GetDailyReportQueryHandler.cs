using Credits.Reporter.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Credits.Reporter.Application.Reports;

/// <summary>
/// Handler for GetDailyReportQuery.
/// Aggregates transactions for a tenant on a specific UTC date.
/// Applies business rules: rejects negative credits, enforces cross-tenant isolation.
/// </summary>
public class GetDailyReportQueryHandler : IRequestHandler<GetDailyReportQuery, DailyReportResponse>
{
    private readonly IUsageTransactionRepository _repository;
    private readonly ILogger<GetDailyReportQueryHandler> _logger;
    
    public GetDailyReportQueryHandler(
        IUsageTransactionRepository repository,
        ILogger<GetDailyReportQueryHandler> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    
    public async Task<DailyReportResponse> Handle(GetDailyReportQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TenantId))
            throw new ArgumentException("TenantId cannot be empty", nameof(request.TenantId));
        
        if (request.Date.Kind != DateTimeKind.Unspecified && request.Date.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Date must be in UTC or unspecified", nameof(request.Date));
        
        // Ensure date is treated as UTC
        var dateUtc = request.Date.Kind == DateTimeKind.Utc ? request.Date : new DateTime(request.Date.Ticks, DateTimeKind.Utc);
        
        // Define the UTC day boundaries
        var startOfDay = new DateTime(dateUtc.Year, dateUtc.Month, dateUtc.Day, 0, 0, 0, DateTimeKind.Utc);
        var endOfDay = startOfDay.AddDays(1).AddTicks(-1);
        
        try
        {
            // Retrieve transactions for the tenant on this date
            var transactions = await _repository.GetByTenantAndDateRangeAsync(
                request.TenantId,
                startOfDay,
                endOfDay,
                cancellationToken);
            
            var transactionList = transactions.ToList();
            
            // Enforce cross-tenant isolation: validate all transactions belong to the requested tenant
            if (transactionList.Any(t => t.TenantId != request.TenantId))
            {
                _logger.LogError("Cross-tenant data leak detected for tenant {TenantId}", request.TenantId);
                throw new InvalidOperationException("Data integrity violation: transactions from other tenants detected");
            }
            
            // Calculate aggregates, excluding negative credits (refunds are handled separately)
            var validTransactions = transactionList
                .Where(t => t.Credits >= 0) // Only count positive credits in usage
                .ToList();
            
            var totalCredits = validTransactions.Sum(t => t.Credits);
            
            _logger.LogInformation(
                "Daily report generated for tenant {TenantId} on {Date}: {TransactionCount} transactions, {TotalCredits} credits",
                request.TenantId,
                dateUtc.Date,
                validTransactions.Count,
                totalCredits);
            
            return new DailyReportResponse
            {
                TenantId = request.TenantId,
                Date = dateUtc.Date,
                TotalCreditsUsed = totalCredits,
                TransactionCount = validTransactions.Count,
                Transactions = validTransactions
                    .Select(t => new TransactionSummary
                    {
                        Id = t.Id,
                        Operation = t.Operation,
                        Credits = t.Credits,
                        Timestamp = t.Timestamp
                    })
                    .ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate daily report for tenant {TenantId} on {Date}", request.TenantId, dateUtc.Date);
            throw;
        }
    }
}
