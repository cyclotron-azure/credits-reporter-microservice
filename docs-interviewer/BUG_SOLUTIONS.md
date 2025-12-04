# Bug Fixes and Solutions

## Overview
This document contains the intentional bugs introduced into the codebase and their solutions. The candidate must identify and fix these bugs to make all tests pass.

**Test Status**: 3 failing tests, 8 passing tests
**Build Status**: Compiles successfully
**Expected Time**: 30-60 minutes for experienced developer

---

## Bug #1: Missing UTC Timestamp Validation

### Location
`src/Domain/UsageTransaction.cs` - Line ~51

### Issue
The UTC timestamp validation is commented out in the `Validate()` method:
```csharp
// TODO: Bug - UTC validation commented out during development
// if (Timestamp.Kind != DateTimeKind.Utc)
//     errors.Add("Timestamp must be in UTC");
```

### Impact
- **Failing Test**: `Validate_WithNonUtcTimestamp_ReturnError`
- **Severity**: HIGH - Allows non-UTC timestamps to be stored, breaking reporting logic
- **Business Impact**: Daily reports rely on UTC timezone for accurate bucketing

### Solution
Uncomment the validation:
```csharp
if (Timestamp.Kind != DateTimeKind.Utc)
    errors.Add("Timestamp must be in UTC");
```

### Why This Matters
- Cross-timezone consistency for global tenants
- Daily report boundaries must be UTC-based
- Prevents timezone-related data aggregation bugs

---

## Bug #2: Missing Negative Credits Validation

### Location
`src/Domain/UsageTransaction.cs` - Line ~56

### Issue
The negative credits validation is commented out:
```csharp
// TODO: Bug - Negative credits validation disabled for testing
// if (Credits < 0 && !Operation.EndsWith("_REFUND", StringComparison.OrdinalIgnoreCase))
//     errors.Add("Credits cannot be negative unless operation is a refund");
```

### Impact
- **Failing Test**: `Validate_WithNegativeCreditsNoRefund_ReturnError`
- **Severity**: HIGH - Allows invalid negative transactions
- **Business Impact**: Revenue leakage, incorrect billing data

### Solution
Uncomment the validation:
```csharp
if (Credits < 0 && !Operation.EndsWith("_REFUND", StringComparison.OrdinalIgnoreCase))
    errors.Add("Credits cannot be negative unless operation is a refund");
```

### Why This Matters
- Prevents accidental negative transactions
- Enforces business rule: only refunds can be negative
- Protects against data integrity issues

---

## Bug #3: Incorrect Error Message Format

### Location
`src/Application/Reports/GetDailyReportQueryHandler.cs` - Line ~56

### Issue
Error message doesn't contain expected "cross-tenant" text:
```csharp
// TODO: Bug - Error message doesn't match expected format
throw new InvalidOperationException("Data integrity violation: transactions from other tenants detected");
```

### Impact
- **Failing Test**: `Handle_WithCrossTenantData_ThrowsException`
- **Severity**: MEDIUM - Test expects specific error message
- **Business Impact**: Less clear error messages for debugging

### Solution
Change the error message to include "cross-tenant":
```csharp
throw new InvalidOperationException("Data integrity violation: cross-tenant data leak detected");
```

### Why This Matters
- Clear error messages aid debugging
- Tests verify business rule enforcement
- Security: cross-tenant isolation is critical

---

## Bug #4: Missing Timestamp Assignment in API Layer

### Location
`src/Api/Endpoints/EndpointExtensions.cs` - Line ~71

### Issue
The `CreateTransactionCommand` doesn't assign the `Timestamp` property:
```csharp
var command = new CreateTransactionCommand
{
    TenantId = request.TenantId,
    Credits = request.Credits,
    Operation = request.Operation,
    // TODO: Bug - Missing timestamp assignment, defaults to DateTime.MinValue
    CorrelationId = request.CorrelationId ?? httpContext.TraceIdentifier
};
```

### Impact
- **Runtime Behavior**: Command handler overwrites with `DateTime.UtcNow`
- **Severity**: MEDIUM - No immediate failure, but poor design
- **Testability**: Cannot test with specific timestamps

### Solution
Option 1 - Accept timestamp from request (if present):
```csharp
var command = new CreateTransactionCommand
{
    TenantId = request.TenantId,
    Credits = request.Credits,
    Operation = request.Operation,
    Timestamp = request.Timestamp ?? DateTime.UtcNow,
    CorrelationId = request.CorrelationId ?? httpContext.TraceIdentifier
};
```

Option 2 - Always use server time (simpler, recommended):
```csharp
var command = new CreateTransactionCommand
{
    TenantId = request.TenantId,
    Credits = request.Credits,
    Operation = request.Operation,
    Timestamp = DateTime.UtcNow,  // Explicit server timestamp
    CorrelationId = request.CorrelationId ?? httpContext.TraceIdentifier
};
```

**Note**: Also update `CreateTransactionCommandHandler.cs` line ~36 to use `request.Timestamp` instead of always overwriting:
```csharp
Timestamp = request.Timestamp  // Use command timestamp instead of overwriting
```

### Why This Matters
- Explicit is better than implicit
- Allows testing with specific timestamps
- Makes timestamp source clear (client vs server)

---

## Verification Steps

### 1. Run Tests Before Fixes
```bash
dotnet test
```
**Expected**: 3 failing tests
- `Validate_WithNonUtcTimestamp_ReturnError`
- `Validate_WithNegativeCreditsNoRefund_ReturnError`
- `Handle_WithCrossTenantData_ThrowsException`

### 2. Apply Fixes
Fix bugs #1, #2, #3 (required for tests to pass)

### 3. Run Tests After Fixes
```bash
dotnet test
```
**Expected**: All 11 tests passing

### 4. Verify Build
```bash
dotnet build
```
**Expected**: Build succeeded

---

## Learning Objectives

By fixing these bugs, the candidate demonstrates:

1. **Code Reading Skills**: Can navigate unfamiliar codebase
2. **Test-Driven Development**: Uses failing tests to guide fixes
3. **Domain Logic Understanding**: Recognizes business rules (UTC, negative credits)
4. **Error Handling**: Understands meaningful error messages
5. **Attention to Detail**: Finds TODOs and commented code
6. **Problem-Solving**: Diagnoses from test failures

---

## Interview Discussion Points

### After Bug Fixes
1. "How did you identify the bugs?"
2. "Why is UTC validation important for this service?"
3. "What's the security risk of the cross-tenant bug?"
4. "Should timestamp come from client or server? Why?"
5. "What other validations might be needed?"

### Code Quality Questions
1. "Are there any other potential bugs you noticed?"
2. "How would you improve error handling?"
3. "What additional tests would you write?"

---

## Additional Bugs (Not Test-Breaking)

### Potential Improvements Candidate Might Notice

1. **No duplicate transaction prevention**
   - Same transaction could be submitted multiple times
   - Solution: Add idempotency key

2. **No rate limiting**
   - Could be abused by malicious tenant
   - Solution: Add rate limiting middleware

3. **No input sanitization**
   - Operation field accepts any string
   - Solution: Validate against allowed operations enum

4. **No pagination on daily reports**
   - Large tenants could timeout
   - Solution: Add cursor-based pagination

5. **Circuit breaker state not distributed**
   - Each instance has separate state
   - Solution: Use Redis for shared circuit breaker state

---

## Summary

**Critical Bugs (Must Fix)**: 3
- UTC validation (Bug #1)
- Negative credits validation (Bug #2)
- Error message format (Bug #3)

**Design Issues (Optional)**: 1
- Timestamp assignment clarity (Bug #4)

**Expected Outcome**: After fixing bugs #1-3, all 11 tests pass.

**Time Estimate**:
- Bug identification: 10-15 minutes
- Fixes: 5-10 minutes
- Verification: 5 minutes
- **Total**: 20-30 minutes

Good luck! 🚀
