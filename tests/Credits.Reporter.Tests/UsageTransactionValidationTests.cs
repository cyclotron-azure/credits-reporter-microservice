using Credits.Reporter.Domain;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Credits.Reporter.Tests;

/// <summary>
/// Unit tests for UsageTransaction domain entity validation rules.
/// </summary>
public class UsageTransactionValidationTests
{
    /// <summary>
    /// Test: Valid transaction passes validation.
    /// </summary>
    [Fact]
    public void Validate_WithValidTransaction_ReturnsEmpty()
    {
        // Arrange
        var transaction = new UsageTransaction
        {
            TenantId = "tenant-123",
            Credits = 100m,
            Operation = "API_CALL",
            Timestamp = DateTime.UtcNow
        };
        
        // Act
        var errors = transaction.Validate();
        
        // Assert
        Assert.Empty(errors);
    }
    
    /// <summary>
    /// Test: Transaction without TenantId fails validation.
    /// </summary>
    [Fact]
    public void Validate_WithoutTenantId_ReturnError()
    {
        // Arrange
        var transaction = new UsageTransaction
        {
            TenantId = string.Empty,
            Credits = 100m,
            Operation = "API_CALL",
            Timestamp = DateTime.UtcNow
        };
        
        // Act
        var errors = transaction.Validate().ToList();
        
        // Assert
        Assert.NotEmpty(errors);
        Assert.Contains("TenantId cannot be empty", errors);
    }
    
    /// <summary>
    /// Test: Transaction without Operation fails validation.
    /// </summary>
    [Fact]
    public void Validate_WithoutOperation_ReturnError()
    {
        // Arrange
        var transaction = new UsageTransaction
        {
            TenantId = "tenant-123",
            Credits = 100m,
            Operation = string.Empty,
            Timestamp = DateTime.UtcNow
        };
        
        // Act
        var errors = transaction.Validate().ToList();
        
        // Assert
        Assert.NotEmpty(errors);
        Assert.Contains("Operation cannot be empty", errors);
    }
    
    /// <summary>
    /// Test: Transaction with non-UTC timestamp fails validation.
    /// </summary>
    [Fact]
    public void Validate_WithNonUtcTimestamp_ReturnError()
    {
        // Arrange
        var transaction = new UsageTransaction
        {
            TenantId = "tenant-123",
            Credits = 100m,
            Operation = "API_CALL",
            Timestamp = new DateTime(2024, 12, 1, 10, 0, 0, DateTimeKind.Local)
        };
        
        // Act
        var errors = transaction.Validate().ToList();
        
        // Assert
        Assert.NotEmpty(errors);
        Assert.Contains("must be in UTC", errors, StringComparer.OrdinalIgnoreCase);
    }
    
    /// <summary>
    /// Test: Negative credits without refund suffix fail validation.
    /// </summary>
    [Fact]
    public void Validate_WithNegativeCreditsNoRefund_ReturnError()
    {
        // Arrange
        var transaction = new UsageTransaction
        {
            TenantId = "tenant-123",
            Credits = -50m,
            Operation = "ADJUSTMENT",
            Timestamp = DateTime.UtcNow
        };
        
        // Act
        var errors = transaction.Validate().ToList();
        
        // Assert
        Assert.NotEmpty(errors);
        Assert.Contains("cannot be negative", errors, StringComparer.OrdinalIgnoreCase);
    }
    
    /// <summary>
    /// Test: Negative credits with refund suffix pass validation.
    /// </summary>
    [Fact]
    public void Validate_WithNegativeCreditsRefund_PassesValidation()
    {
        // Arrange
        var transaction = new UsageTransaction
        {
            TenantId = "tenant-123",
            Credits = -50m,
            Operation = "API_CALL_REFUND",
            Timestamp = DateTime.UtcNow
        };
        
        // Act
        var errors = transaction.Validate();
        
        // Assert
        Assert.Empty(errors);
    }
}
