using Credits.Reporter.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Credits.Reporter.Application.Transactions;

/// <summary>
/// Handler for CreateTransactionCommand.
/// Validates, persists, and logs transactions.
/// </summary>
public class CreateTransactionCommandHandler : IRequestHandler<CreateTransactionCommand, TransactionResponse>
{
    private readonly IUsageTransactionRepository _repository;
    private readonly IObservabilityService _observability;
    private readonly ILogger<CreateTransactionCommandHandler> _logger;
    
    public CreateTransactionCommandHandler(
        IUsageTransactionRepository repository,
        IObservabilityService observability,
        ILogger<CreateTransactionCommandHandler> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _observability = observability ?? throw new ArgumentNullException(nameof(observability));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    
    public async Task<TransactionResponse> Handle(CreateTransactionCommand request, CancellationToken cancellationToken)
    {
        // Create domain entity
        var transaction = new UsageTransaction
        {
            TenantId = request.TenantId,
            Credits = request.Credits,
            Operation = request.Operation,
            CorrelationId = request.CorrelationId,
            Timestamp = DateTime.UtcNow
        };
        
        // Validate business rules
        var validationErrors = transaction.Validate().ToList();
        if (validationErrors.Any())
        {
            _logger.LogWarning("Transaction validation failed: {Errors}", string.Join("; ", validationErrors));
            throw new InvalidOperationException($"Transaction validation failed: {string.Join("; ", validationErrors)}");
        }
        
        try
        {
            // Persist to Cosmos DB
            var persisted = await _repository.AddAsync(transaction, cancellationToken);
            _logger.LogInformation("Transaction {TransactionId} persisted for tenant {TenantId}", persisted.Id, persisted.TenantId);
            
            // Log to ADX for observability
            await _observability.LogTransactionAsync(persisted, cancellationToken);
            
            return new TransactionResponse
            {
                Id = persisted.Id,
                TenantId = persisted.TenantId,
                Credits = persisted.Credits,
                Operation = persisted.Operation,
                Timestamp = persisted.Timestamp
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create transaction for tenant {TenantId}", request.TenantId);
            throw;
        }
    }
}
