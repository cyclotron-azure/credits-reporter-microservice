using MediatR;

namespace Credits.Reporter.Application.Transactions;

/// <summary>
/// DTO for incoming transaction requests.
/// </summary>
public class CreateTransactionRequest
{
    public string TenantId { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public string Operation { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
}

/// <summary>
/// Command to create and persist a usage transaction.
/// Implements CQRS pattern for command handling.
/// </summary>
public class CreateTransactionCommand : IRequest<TransactionResponse>
{
    public string TenantId { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public string Operation { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
}

/// <summary>
/// Response DTO for transaction operations.
/// </summary>
public class TransactionResponse
{
    public string Id { get; set; } = string.Empty;
    public string TenantId { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public string Operation { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}
