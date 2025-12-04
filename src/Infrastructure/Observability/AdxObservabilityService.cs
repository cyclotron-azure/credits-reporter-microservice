using Credits.Reporter.Domain;
using Microsoft.Extensions.Logging;
// Note: Kusto packages commented out - no .NET 8 compatible version available
// To enable ADX telemetry, upgrade to .NET 9 and uncomment Kusto packages in .csproj
// using Kusto.Data;
// using Kusto.Data.Net.Client;
// using Kusto.Ingest;

namespace Credits.Reporter.Infrastructure.Observability;

/// <summary>
/// Azure Data Explorer (Kusto) observability service.
/// NOTE: Currently disabled - Kusto SDK requires .NET 9+
/// Use NoOpObservabilityService for now, or upgrade to .NET 9 to enable ADX telemetry.
/// </summary>
public class AdxObservabilityService : IObservabilityService
{
    private readonly ILogger<AdxObservabilityService> _logger;
    
    public AdxObservabilityService(ILogger<AdxObservabilityService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _logger.LogWarning("AdxObservabilityService is disabled - Kusto SDK requires .NET 9+. Using NoOp mode.");
    }
    
    public Task LogTransactionAsync(UsageTransaction transaction, CancellationToken cancellationToken = default)
    {
        if (transaction == null)
            throw new ArgumentNullException(nameof(transaction));
        
        _logger.LogDebug(
            "ADX logging disabled. Transaction {TransactionId} from tenant {TenantId} not logged to ADX.",
            transaction.Id,
            transaction.TenantId);
        
        return Task.CompletedTask;
    }
    
    public Task LogEventAsync(string eventName, Dictionary<string, string> properties, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(eventName))
            throw new ArgumentException("Event name cannot be empty", nameof(eventName));
        
        _logger.LogDebug("ADX logging disabled. Event {EventName} not logged to ADX.", eventName);
        
        return Task.CompletedTask;
    }
}
