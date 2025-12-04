namespace Credits.Reporter.Domain;

/// <summary>
/// Repository interface for UsageTransaction persistence.
/// Implementation handles Cosmos DB operations.
/// </summary>
public interface IUsageTransactionRepository
{
    /// <summary>
    /// Persists a usage transaction.
    /// </summary>
    Task<UsageTransaction> AddAsync(UsageTransaction transaction, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Retrieves transactions for a given tenant within a date range.
    /// </summary>
    Task<IEnumerable<UsageTransaction>> GetByTenantAndDateRangeAsync(
        string tenantId,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Retrieves a single transaction by ID.
    /// </summary>
    Task<UsageTransaction?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default);
}
