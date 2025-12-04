# Task Instructions for Candidate

## Your Task

You've been provided with a partially complete ASP.NET Core microservice. Your job is to:

1. **Fix the failing tests** - 3 tests are currently failing
2. **Understand the architecture** - Review the CQRS pattern and domain logic
3. **Verify your fixes** - All 11 tests should pass when you're done

## Getting Started

### 1. Build the Project
```bash
dotnet restore
dotnet build
```

### 2. Run the Tests
```bash
dotnet test
```

**Expected Output**: 3 failing tests, 8 passing tests

### 3. Identify the Bugs

Look at the test failures and examine the code. The tests will tell you:
- What validation is expected
- Where to look in the codebase
- What the correct behavior should be

**Hint**: Check the domain validation logic and error messages.

### 4. Fix the Bugs

Make the necessary code changes to fix the failing tests. Look for:
- TODO comments in the code
- Commented-out code that might need to be enabled
- Error messages that don't match expectations

### 5. Verify Your Fixes

```bash
dotnet test
```

**Expected Output**: All 11 tests passing ✅

## Project Structure

```
src/
├── Domain/             # Business entities and validation
├── Application/        # CQRS handlers (commands and queries)
├── Infrastructure/     # External services (Cosmos DB, JWT)
└── Api/               # REST API endpoints

tests/
└── Credits.Reporter.Tests/  # Unit tests
```

## Key Files to Review

- `src/Domain/UsageTransaction.cs` - Domain entity with validation
- `src/Application/Reports/GetDailyReportQueryHandler.cs` - Daily report logic
- `tests/Credits.Reporter.Tests/` - Failing tests show expected behavior

## Documentation

See the `docs-candidate/` folder for:
- **README.md** - Complete project overview
- **GETTING_STARTED.md** - How to run the application
- **LOCAL_AUTH_GUIDE.md** - JWT authentication details
- **ADR-001-CQRS-Pattern.md** - Architecture decisions

## Time Estimate

**Expected time**: 20-30 minutes for bug fixes

## Success Criteria

✅ All 11 tests pass  
✅ Build succeeds with no errors  
✅ You can explain what bugs you found and why they were bugs  

## Need Help?

If you get stuck:
1. Read the test failure messages carefully
2. Look at the test code to understand expectations
3. Search for TODO comments in the source code
4. Review the validation logic in the Domain layer

Good luck! 🚀
