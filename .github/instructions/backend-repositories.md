Data access responsibilities
- Keep repositories focused on persistence concerns only; business rules belong in Services.
- Expose async CRUD operations and query methods that return domain entities or minimal projection types.

Entity Framework Core (relational) guidance
- Register DbContext with DI in `Program.cs`/`Startup.cs` using the provider configured in `appsettings`.
- Use separate DbContext per bounded context only if necessary; prefer single DbContext for the primary relational domain.
- Configure model mappings in `OnModelCreating` using the Fluent API; avoid attribute-only mappings for complex configurations.
- Migrations
  - Use EF Migrations: keep migration files in `Migrations/` and include migration notes in PRs.
  - Apply migrations in CI/CD or at deployment; for local dev use `dotnet ef database update`.
- Performance
  - Configure indexes and use explicit projection queries to reduce tracked entities.
  - Use No-Tracking queries for read-only scenarios.

DynamoDB guidance
- Use DynamoDB for denormalized, high-throughput, or low-latency access patterns (event sourcing read models, caches, etc.).
- Access strategy
  - Wrap AWS SDK calls in a persistence adapter or repository so controller/service code does not reference SDK types directly.
  - Design partition keys and GSIs for common access patterns; avoid hot partitions.
  - Use attribute/mapper classes to translate between domain DTOs and DynamoDB item shapes.
- Consistency & transactions
  - Prefer idempotent writes and compensating flows over distributed transactions.
  - When transactions are required across DynamoDB items, use DynamoDB TransactWrite where applicable.
- Operational
  - Implement retries with exponential backoff and handle provisioned throughput exceptions.
  - Use TTLs for ephemeral items and set sensible capacity/auto-scaling.

Repository pattern & API
- Interface-first: define `I<Entity>Repository` for each aggregate root with methods scoped to use cases (e.g., `GetByIdAsync`, `FindByFilterAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`).
- Implementation
  - Keep EF Core repositories thin: map DbSet access and persist changes through a unit-of-work or DbContext SaveChangesAsync.
  - For DynamoDB repositories, encapsulate table names, key schema, and serializer/mapper details inside the implementation.
- Transactions
  - Use a unit-of-work pattern for multi-repository EF Core transactions (explicit DbContext transaction scope).
  - Avoid distributed transactions across EF Core and DynamoDB; model with eventual consistency and compensating actions.

Testing & local dev
- EF Core: use the in-memory provider or SQLite in-memory for unit tests; prefer integration tests against a containerized SQL instance for higher fidelity.
- DynamoDB: use LocalStack or DynamoDB Local in CI for integration tests; mock SDK client for unit tests.

Observability
- Repositories should emit structured logs for major events and errors and surface metrics for latencies and error rates.

Security
- Sanitize inputs used in dynamic queries; use parameterized queries or LINQ expressions to avoid injection risks.

Release notes
- Document schema changes and DynamoDB table changes separately; record migration steps and rollbacks.
