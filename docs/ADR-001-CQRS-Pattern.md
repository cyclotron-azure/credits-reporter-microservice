# ADR-001: CQRS Pattern with MediatR for Command/Query Separation

## Status
Accepted

## Context
The Credits Reporter microservice needs to handle two distinct types of operations:
1. **Commands**: Ingesting usage transactions (POST /api/transactions)
2. **Queries**: Retrieving aggregated daily reports (GET /api/reports/daily)

These operations have different characteristics:
- **Commands** require validation, persistence, and side effects (ADX logging)
- **Queries** are read-only operations with no side effects

### Decision Drivers
- **Separation of Concerns**: Commands and queries should be handled independently
- **Testability**: CQRS makes it easier to test business logic in isolation
- **Scalability**: Read and write paths can be scaled independently
- **Maintainability**: Clear responsibility boundaries make code easier to understand and modify
- **Resilience**: Queries can be cached; commands require strong consistency

## Decision
We adopt the **CQRS (Command Query Responsibility Segregation)** pattern using **MediatR** for in-process mediation.

### Implementation Strategy

#### Commands (Write Operations)
- `CreateTransactionCommand` encapsulates transaction creation
- `CreateTransactionCommandHandler` owns:
  - Domain validation (business rules)
  - Persistence to Cosmos DB
  - ADX telemetry logging
  - Error handling and resilience

#### Queries (Read Operations)
- `GetDailyReportQuery` encapsulates report retrieval
- `GetDailyReportQueryHandler` owns:
  - Aggregation logic
  - Cross-tenant isolation enforcement
  - UTC date bucketing
  - Filtering rules (e.g., excluding negative credits)

### Mediator Pattern with MediatR
MediatR is used to:
- **Decouple handlers from callers**: Endpoints don't directly instantiate handlers
- **Provide routing**: Automatically routes commands/queries to appropriate handlers
- **Enable pipelines**: Future middleware for logging, tracing, validation

```csharp
// Endpoint simply sends via mediator
var response = await mediator.Send(command, cancellationToken);

// MediatR routes to CreateTransactionCommandHandler
```

## Benefits
1. **Clear Responsibility**: Each handler has a single well-defined purpose
2. **Testability**: Handlers can be tested with mocked repositories
3. **Flexibility**: Easy to add cross-cutting concerns (logging, tracing) via MediatR pipelines
4. **Scalability**: Write and read models can diverge if needed (eventual implementation)
5. **Resilience**: Commands can implement retry policies independently of queries

## Alternatives Considered

### Alternative 1: Service Layer Pattern
- **Pros**: Simpler, familiar pattern
- **Cons**: Less explicit separation; handlers become "service locators"
- **Rejected**: No clear boundary between read and write logic

### Alternative 2: Direct Handler Instantiation
- **Pros**: Minimal dependencies
- **Cons**: Tight coupling; harder to add cross-cutting concerns later
- **Rejected**: Violates DI principles; harder to test

## Implementation Details

### Directory Structure
```
Application/
├── Transactions/
│   ├── CreateTransactionCommand.cs
│   └── CreateTransactionCommandHandler.cs
└── Reports/
    ├── GetDailyReportQuery.cs
    └── GetDailyReportQueryHandler.cs
```

### Registration
```csharp
services.AddMediatR(typeof(CreateTransactionCommand));
```

## Risks and Mitigations

| Risk | Mitigation |
|------|-----------|
| Adds abstraction layer | Documentation and examples make it clear; benefits outweigh complexity |
| Performance overhead | Minimal; in-process mediation has negligible latency |
| Learning curve | Team documentation and code comments provided |

## Related Decisions
- **Resilience (Polly)**: Applied at the repository level, independent of CQRS
- **Observability (OpenTelemetry)**: Captured at handler level for cross-cutting visibility
- **Validation**: Domain entity validation in handlers before persistence

## Timeline
- **Implemented**: Phase 1 (Microservice scaffold)
- **Review**: Post-launch; assess need for derived read models

---

**Author**: Architecture Team  
**Date**: December 4, 2024  
**Reviewers**: TBD
