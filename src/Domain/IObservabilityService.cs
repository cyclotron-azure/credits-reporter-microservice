namespace Credits.Reporter.Domain;

/// <summary>
/// Service interface for logging telemetry to Azure Data Explorer (Kusto).
/// </summary>
public interface IObservabilityService
{
    /// <summary>
    /// Logs a transaction to the ADX TransactionsRaw table.
    /// </summary>
    Task LogTransactionAsync(UsageTransaction transaction, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Logs a custom event to ADX.
    /// </summary>
    Task LogEventAsync(string eventName, Dictionary<string, string> properties, CancellationToken cancellationToken = default);
}
