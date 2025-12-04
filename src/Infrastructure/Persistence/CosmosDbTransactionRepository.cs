using Azure.Data.Tables;
using Credits.Reporter.Domain;
using Microsoft.Extensions.Logging;

namespace Credits.Reporter.Infrastructure.Persistence;

/// <summary>
/// Cosmos DB repository implementation for UsageTransaction.
/// Uses partition key /tenantId for efficient queries and cross-tenant isolation.
/// </summary>
public class CosmosDbTransactionRepository : IUsageTransactionRepository
{
    private readonly Microsoft.Azure.Cosmos.Container _container;
    private readonly ILogger<CosmosDbTransactionRepository> _logger;
    
    public CosmosDbTransactionRepository(
        Microsoft.Azure.Cosmos.Container container,
        ILogger<CosmosDbTransactionRepository> logger)
    {
        _container = container ?? throw new ArgumentNullException(nameof(container));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }
    
    public async Task<UsageTransaction> AddAsync(UsageTransaction transaction, CancellationToken cancellationToken = default)
    {
        if (transaction == null)
            throw new ArgumentNullException(nameof(transaction));
        
        try
        {
            var response = await _container.CreateItemAsync(
                transaction,
                new Microsoft.Azure.Cosmos.PartitionKey(transaction.TenantId),
                cancellationToken: cancellationToken);
            
            _logger.LogDebug(
                "Transaction {Id} persisted. RU consumed: {RequestCharge}",
                response.Resource.Id,
                response.RequestCharge);
            
            return response.Resource;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to add transaction for tenant {TenantId}", transaction.TenantId);
            throw;
        }
    }
    
    public async Task<IEnumerable<UsageTransaction>> GetByTenantAndDateRangeAsync(
        string tenantId,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new ArgumentException("TenantId cannot be empty", nameof(tenantId));
        
        try
        {
            var query = _container.GetItemQueryIterator<UsageTransaction>(
                new Microsoft.Azure.Cosmos.QueryDefinition(
                    @"SELECT * FROM c
                      WHERE c.tenantId = @tenantId
                        AND c.timestamp >= @startTime
                        AND c.timestamp <= @endTime
                      ORDER BY c.timestamp ASC")
                .WithParameter("@tenantId", tenantId)
                .WithParameter("@startTime", startUtc)
                .WithParameter("@endTime", endUtc),
                requestOptions: new Microsoft.Azure.Cosmos.QueryRequestOptions
                {
                    PartitionKey = new Microsoft.Azure.Cosmos.PartitionKey(tenantId)
                });
            
            var transactions = new List<UsageTransaction>();
            
            while (query.HasMoreResults)
            {
                var response = await query.ReadNextAsync(cancellationToken);
                transactions.AddRange(response);
                
                _logger.LogDebug(
                    "Retrieved {Count} transactions for tenant {TenantId}. RU consumed: {RequestCharge}",
                    response.Count,
                    tenantId,
                    response.RequestCharge);
            }
            
            return transactions;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve transactions for tenant {TenantId}", tenantId);
            throw;
        }
    }
    
    public async Task<UsageTransaction?> GetByIdAsync(string id, string tenantId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Id cannot be empty", nameof(id));
        
        if (string.IsNullOrWhiteSpace(tenantId))
            throw new ArgumentException("TenantId cannot be empty", nameof(tenantId));
        
        try
        {
            var response = await _container.ReadItemAsync<UsageTransaction>(
                id,
                new Microsoft.Azure.Cosmos.PartitionKey(tenantId),
                cancellationToken: cancellationToken);
            
            _logger.LogDebug("Retrieved transaction {Id} for tenant {TenantId}", id, tenantId);
            return response.Resource;
        }
        catch (Microsoft.Azure.Cosmos.CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogDebug("Transaction {Id} not found for tenant {TenantId}", id, tenantId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve transaction {Id} for tenant {TenantId}", id, tenantId);
            throw;
        }
    }
}
