using Credits.Reporter.Application.Reports;
using Credits.Reporter.Domain;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Credits.Reporter.Tests;

/// <summary>
/// Unit tests for daily aggregation business logic.
/// Tests cross-tenant isolation, negative credit handling, and UTC bucketing.
/// </summary>
public class DailyAggregationTests
{
    private readonly Mock<IUsageTransactionRepository> _mockRepository;
    private readonly Mock<ILogger<GetDailyReportQueryHandler>> _mockLogger;
    private readonly GetDailyReportQueryHandler _handler;
    
    public DailyAggregationTests()
    {
        _mockRepository = new Mock<IUsageTransactionRepository>();
        _mockLogger = new Mock<ILogger<GetDailyReportQueryHandler>>();
        _handler = new GetDailyReportQueryHandler(_mockRepository.Object, _mockLogger.Object);
    }
    
    /// <summary>
    /// Test 1: Positive credits are correctly aggregated in daily report.
    /// </summary>
    [Fact]
    public async Task Handle_WithPositiveCredits_AggregatesCorrectly()
    {
        // Arrange
        const string tenantId = "tenant-123";
        var date = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        
        var transactions = new List<UsageTransaction>
        {
            new()
            {
                Id = "tx-1",
                TenantId = tenantId,
                Credits = 100m,
                Operation = "API_CALL",
                Timestamp = new DateTime(2024, 12, 1, 10, 30, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = "tx-2",
                TenantId = tenantId,
                Credits = 50m,
                Operation = "STORAGE",
                Timestamp = new DateTime(2024, 12, 1, 14, 45, 0, DateTimeKind.Utc)
            }
        };
        
        _mockRepository
            .Setup(r => r.GetByTenantAndDateRangeAsync(
                It.Is<string>(s => s == tenantId),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactions);
        
        var query = new GetDailyReportQuery { TenantId = tenantId, Date = date };
        
        // Act
        var result = await _handler.Handle(query, CancellationToken.None);
        
        // Assert
        Assert.NotNull(result);
        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal(date, result.Date);
        Assert.Equal(150m, result.TotalCreditsUsed);
        Assert.Equal(2, result.TransactionCount);
    }
    
    /// <summary>
    /// Test 2: Negative credits (non-refund) are excluded from aggregation.
    /// </summary>
    [Fact]
    public async Task Handle_WithNegativeCredits_ExcludesFromAggregation()
    {
        // Arrange
        const string tenantId = "tenant-123";
        var date = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        
        var transactions = new List<UsageTransaction>
        {
            new()
            {
                Id = "tx-1",
                TenantId = tenantId,
                Credits = 100m,
                Operation = "API_CALL",
                Timestamp = new DateTime(2024, 12, 1, 10, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = "tx-2",
                TenantId = tenantId,
                Credits = -30m,
                Operation = "ADJUSTMENT",
                Timestamp = new DateTime(2024, 12, 1, 12, 0, 0, DateTimeKind.Utc)
            }
        };
        
        _mockRepository
            .Setup(r => r.GetByTenantAndDateRangeAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactions);
        
        var query = new GetDailyReportQuery { TenantId = tenantId, Date = date };
        
        // Act
        var result = await _handler.Handle(query, CancellationToken.None);
        
        // Assert
        Assert.Equal(100m, result.TotalCreditsUsed);
        Assert.Single(result.Transactions); // Only positive credits counted
    }
    
    /// <summary>
    /// Test 3: Cross-tenant isolation enforced - transactions from other tenants rejected.
    /// </summary>
    [Fact]
    public async Task Handle_WithCrossTenantData_ThrowsException()
    {
        // Arrange
        const string tenantId = "tenant-123";
        var date = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        
        // Malicious: returns transactions from a different tenant
        var transactions = new List<UsageTransaction>
        {
            new()
            {
                Id = "tx-1",
                TenantId = tenantId,
                Credits = 100m,
                Operation = "API_CALL",
                Timestamp = new DateTime(2024, 12, 1, 10, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = "tx-2",
                TenantId = "malicious-tenant",
                Credits = 1000m,
                Operation = "FRAUD",
                Timestamp = new DateTime(2024, 12, 1, 11, 0, 0, DateTimeKind.Utc)
            }
        };
        
        _mockRepository
            .Setup(r => r.GetByTenantAndDateRangeAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactions);
        
        var query = new GetDailyReportQuery { TenantId = tenantId, Date = date };
        
        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(query, CancellationToken.None));
        
        Assert.Contains("cross-tenant", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
    
    /// <summary>
    /// Test 4: UTC date bucketing - transactions bucketed correctly by UTC date.
    /// </summary>
    [Fact]
    public async Task Handle_WithMidnightBoundary_BucketsCorrectly()
    {
        // Arrange
        const string tenantId = "tenant-123";
        var queryDate = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        
        var transactions = new List<UsageTransaction>
        {
            new()
            {
                Id = "tx-1",
                TenantId = tenantId,
                Credits = 100m,
                Operation = "EARLY_MORNING",
                Timestamp = new DateTime(2024, 12, 1, 0, 0, 1, DateTimeKind.Utc) // Just after midnight
            },
            new()
            {
                Id = "tx-2",
                TenantId = tenantId,
                Credits = 50m,
                Operation = "LATE_EVENING",
                Timestamp = new DateTime(2024, 12, 1, 23, 59, 59, DateTimeKind.Utc) // Just before next midnight
            }
        };
        
        _mockRepository
            .Setup(r => r.GetByTenantAndDateRangeAsync(
                It.Is<string>(s => s == tenantId),
                It.Is<DateTime>(d => d.Date == queryDate.Date && d.Hour == 0),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(transactions);
        
        var query = new GetDailyReportQuery { TenantId = tenantId, Date = queryDate };
        
        // Act
        var result = await _handler.Handle(query, CancellationToken.None);
        
        // Assert
        Assert.Equal(150m, result.TotalCreditsUsed);
        Assert.Equal(2, result.TransactionCount);
        Assert.All(result.Transactions, tx => Assert.Equal(2024, tx.Timestamp.Year));
    }
    
    /// <summary>
    /// Test 5: Empty report for tenant with no transactions on date.
    /// </summary>
    [Fact]
    public async Task Handle_WithNoTransactions_ReturnsEmptyReport()
    {
        // Arrange
        const string tenantId = "tenant-123";
        var date = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        
        _mockRepository
            .Setup(r => r.GetByTenantAndDateRangeAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<UsageTransaction>());
        
        var query = new GetDailyReportQuery { TenantId = tenantId, Date = date };
        
        // Act
        var result = await _handler.Handle(query, CancellationToken.None);
        
        // Assert
        Assert.Equal(tenantId, result.TenantId);
        Assert.Equal(0m, result.TotalCreditsUsed);
        Assert.Equal(0, result.TransactionCount);
        Assert.Empty(result.Transactions);
    }
}
