namespace Credits.Reporter.Domain;

/// <summary>
/// Core domain entity representing a usage transaction.
/// Value objects and business rules are encapsulated here.
/// </summary>
public class UsageTransaction
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    
    /// <summary>
    /// Tenant identifier - partition key for Cosmos DB.
    /// </summary>
    public string TenantId { get; set; } = string.Empty;
    
    /// <summary>
    /// Credits used in this transaction. Can be positive (usage) or negative (refund).
    /// </summary>
    public decimal Credits { get; set; }
    
    /// <summary>
    /// Operation type (e.g., "API_CALL", "STORAGE", "COMPUTE").
    /// </summary>
    public string Operation { get; set; } = string.Empty;
    
    /// <summary>
    /// Timestamp of the transaction in UTC.
    /// </summary>
    public DateTime Timestamp { get; set; }
    
    /// <summary>
    /// Additional metadata or correlation ID.
    /// </summary>
    public string? CorrelationId { get; set; }
    
    /// <summary>
    /// Validates the transaction according to business rules.
    /// </summary>
    /// <returns>List of validation errors; empty if valid.</returns>
    public IEnumerable<string> Validate()
    {
        var errors = new List<string>();
        
        if (string.IsNullOrWhiteSpace(TenantId))
            errors.Add("TenantId cannot be empty");
        
        if (string.IsNullOrWhiteSpace(Operation))
            errors.Add("Operation cannot be empty");
        
        if (Timestamp == default)
            errors.Add("Timestamp must be set");
        
        // if (Timestamp.Kind != DateTimeKind.Utc)
        //     errors.Add("Timestamp must be in UTC");
        
        // Business rule: reject negative credits (only allow negative for explicit refunds)
        // In production, you might want to track refunds differently
        // if (Credits < 0 && !Operation.EndsWith("_REFUND", StringComparison.OrdinalIgnoreCase))
        //     errors.Add("Credits cannot be negative unless operation is a refund");
        
        return errors;
    }
}

/// <summary>
/// Aggregated daily report for a tenant.
/// </summary>
public class DailyCreditReport
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string TenantId { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal TotalCreditsUsed { get; set; }
    public int TransactionCount { get; set; }
    public DateTime GeneratedAt { get; set; }
}
