---

# General Tech Stack Questions

## 1) .NET/C#: async/await best practices in ASP.NET Core for I/O-bound work. When (if ever) use Task.Run in a web API?

**Best practices**

* Use `async` all the way for I/O-bound work: EF Core (`ToListAsync`), HTTP (`HttpClient.SendAsync`), file/stream I/O (`ReadAsync`/`WriteAsync`), messaging clients, etc.
* Avoid blocking calls (`.Result`, `.Wait()`) — they can cause thread pool starvation and deadlocks.
* Use `CancellationToken` on endpoints and pass it through to EF/HTTP calls so requests cancel cleanly when the client disconnects.
* Prefer `ConfigureAwait(false)` in libraries, but in ASP.NET Core it’s generally unnecessary because there’s no legacy SynchronizationContext.
* Keep async methods small and composable; don’t wrap synchronous CPU work in async unless you truly offload it.

**Task.Run in a Web API**

* **Almost never** for I/O-bound work — it wastes thread pool threads.
* Acceptable cases:

  * Offloading **CPU-bound** work you cannot avoid (e.g., heavy hashing, image processing) *and* you can tolerate extra latency and you’re careful about throughput.
  * Bridging a **legacy synchronous API** that blocks for a long time.
* Prefer background processing (queue + worker) over `Task.Run` for “do later” work, because `Task.Run` still runs inside the web process and competes with request threads.

---

## 2) ASP.NET Core: Minimal APIs vs controller-based—pros/cons and when you prefer each.

**Minimal APIs**

* Pros: low ceremony, great for small services, fast iteration, simple vertical slice endpoints.
* Cons: can become messy at scale if not structured; advanced concerns (filters, versioning conventions, complex model binding) may require more explicit patterns.

**Controllers**

* Pros: strong conventions, mature ecosystem, filters, model binding/validation patterns, attribute routing, better for large APIs with many endpoints and cross-cutting concerns.
* Cons: more boilerplate.

**Preference**

* Minimal APIs for small internal services, prototypes, or highly focused microservices.
* Controllers for larger “product APIs” requiring consistent policies, versioning, documentation, and organization.

---

## 3) EF Core: Tracking vs AsNoTracking(). How to implement optimistic concurrency safely?

**Tracking**

* Default behavior. EF tracks entities for change detection.
* Best for **write flows** where you modify entities and call `SaveChangesAsync`.

**AsNoTracking()**

* Faster reads, lower memory usage.
* Best for **read-only queries** (list pages, reports).
* Use `AsNoTrackingWithIdentityResolution()` if you want deduped references for graphs without full tracking.

**Optimistic concurrency**

* Add a concurrency token (SQL Server `rowversion`).
* Mark it as concurrency token (`[Timestamp]` or Fluent config).
* Send it to clients as ETag; require `If-Match` on updates.
* On `DbUpdateConcurrencyException`, return `412 Precondition Failed` (or 409) and ask the client to refresh.

---

## 4) Validation: Where do you enforce business rules (DTO vs domain vs DB)? FluentValidation or manual?

**Layering**

* **DTO/API layer**: input shape validation (required fields, format, ranges), quick “cheap” checks.
* **Domain/service layer**: business invariants (allowed status transitions, currency/country rules).
* **DB layer**: constraints for data integrity (FKs, unique indexes, not-null, check constraints where appropriate).

**FluentValidation vs manual**

* FluentValidation is excellent for complex validation rules, conditional validation, and clean separation.
* Manual validation is fine for small projects; can become messy as rules grow.
* In a senior codebase, I prefer FluentValidation for input validation + domain services for business invariants.

---

## 5) Exception Handling: global handlers and Problem Details (RFC7807); what should error contracts look like?

Use a global exception handler (middleware or `UseExceptionHandler`) that returns **ProblemDetails**:

* `type`, `title`, `status`, `detail`, `instance`
* Add `traceId` and correlation id in extensions.
* For validation: return `ValidationProblemDetails` with `errors` dictionary.

**Principles**

* Don’t leak stack traces or internal details in production.
* Use consistent error codes (e.g., `errorCode`) and message for UI.
* Map known exceptions to 400/404/409/412; unknown to 500.

---

## 6) API Design: REST search endpoints—query params, pagination metadata, sorting; when GraphQL preferable; N+1 pitfalls.

**Search endpoints**

* Use query params for filters: `?status=1&customerId=...&search=...`
* Pagination: `page` + `pageSize` or `offset` + `limit`
* Return metadata: `{ items, page, pageSize, totalCount }`
* Sorting: `sort=createdAt&dir=desc` or `sort=-createdAt`

**GraphQL**

* Prefer when clients need highly flexible selection sets across many related resources and REST would cause over/under-fetching.
* Be careful: GraphQL can amplify N+1 unless you use batching/data loaders.

**N+1 pitfalls**

* In REST: returning nested resources can cause many DB queries if you lazy-load.
* Fix using eager loading (`Include`) or projections (`Select`) to a DTO in one query.

---

## 7) Security (Entra): Validating JWT via Microsoft.Identity.Web, mapping roles/claims, token lifetimes, policy-based auth.

* Use `Microsoft.Identity.Web` to validate Entra-issued tokens:

  * issuer/audience validation
  * key rollover handled via metadata
* Map roles from `roles` or `groups` claims depending on setup.
* Prefer **policy-based authorization** using claims/permissions rather than roles everywhere.
* Token lifetimes:

  * short-lived access tokens (5–60 min)
  * refresh tokens (client-specific, more guarded)
* For APIs: validate `aud`, `iss`, `exp`, `nbf`, `scp/roles`.

---

## 8) Messaging (RabbitMQ): exchange types, durability, at-least-once delivery, idempotency/dedup. When use outbox?

**Exchange types**

* Direct: routingKey exact match
* Topic: pattern matching (`order.*`)
* Fanout: broadcast
* Headers: route via headers

**Durability**

* Durable exchange + durable queues + persistent messages (`delivery_mode=2`).

**Delivery semantics**

* RabbitMQ typically gives **at-least-once** (messages can be redelivered).
* Consumers must be **idempotent** (dedupe table, unique keys, upserts).

**Outbox**

* Use when you must guarantee “DB commit and message publish” consistency.
* Atomically insert Outbox row with domain transaction; a dispatcher publishes later.
* Especially important when message loss/duplication has real business impact.

---

## 9) Frontend (React+TS): state management (Context vs Redux Toolkit vs SWR/RTK Query); type-safe contracts.

* Context: good for small global state (theme, auth token).
* Redux Toolkit: good for complex UI state + predictable reducers; more boilerplate.
* RTK Query / SWR: best for server state (caching, invalidation, retries, dedupe).
* Type-safe contracts:

  * Generate types from OpenAPI (preferred) or share DTO schema.
  * Keep `api.ts` as the single gateway for HTTP to avoid drift.
  * Validate with runtime schema (zod) for extra safety if desired.

---

## 10) Testing/CI: test pyramid; unit vs integration vs E2E; CI gates.

**Pyramid**

* Unit tests: domain rules (status transitions, validation).
* Integration tests: API endpoints with DB (Testcontainers) + auth.
* Contract tests: verify API responses match DTOs / OpenAPI.
* E2E: few critical UI flows (create customer → create order → update status).

**CI gates**

* Build + tests required
* Formatting/lint
* Basic SAST (CodeQL)
* Dependency scan (Dependabot, `dotnet list package --vulnerable`)
* Optional: coverage thresholds (not too strict early).

---

## 11) Performance/Scalability/Observability: write spikes, indexing, caching, correlation IDs, tracing, SLOs.

* Handle write spikes: queue work (RabbitMQ), throttle producers, use backpressure (prefetch).
* Indexing: align with query patterns; covering indexes for listing endpoints.
* Caching: for reads (customers, reference data), use memory/Redis; cache carefully with invalidation.
* Correlation: propagate `X-Correlation-Id` end-to-end; log it in API and worker; include in message headers.
* Tracing: OpenTelemetry + traceparent.
* SLOs: define latency/error budgets; monitor p95 latency, queue depth, DLQ count.

---

# SQL Section (SQL Server) — Senior Level

## 1) Pagination Query

Return a customer’s orders (status, createdAt, totalAmount), sorted by createdAt DESC, plus separate COUNT(*).

```sql
DECLARE @CustomerId UNIQUEIDENTIFIER = @CustomerId;
DECLARE @Offset INT = @Offset;
DECLARE @PageSize INT = @PageSize;

-- Total count
SELECT COUNT(*) AS TotalCount
FROM dbo.Orders o
WHERE o.CustomerId = @CustomerId;

-- Page
SELECT
    o.Id,
    o.Status,
    o.CreatedAtUtc AS CreatedAt,
    o.TotalAmount
FROM dbo.Orders o
WHERE o.CustomerId = @CustomerId
ORDER BY o.CreatedAtUtc DESC
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
```

---

## 2) Top Spenders (last 90 days) include customers with zero orders

```sql
SELECT TOP (10)
    c.Id,
    c.Name,
    COALESCE(SUM(o.TotalAmount), 0) AS TotalSpendLast90Days
FROM dbo.Customers c
LEFT JOIN dbo.Orders o
    ON o.CustomerId = c.Id
    AND o.CreatedAtUtc >= DATEADD(DAY, -90, SYSUTCDATETIME())
GROUP BY c.Id, c.Name
ORDER BY TotalSpendLast90Days DESC;
```

---

## 3) Indexing

Frequent reads: Orders by (CustomerId, Status, CreatedAt)

Recommended nonclustered index:

```sql
CREATE INDEX IX_Orders_Customer_Status_CreatedAt
ON dbo.Orders (CustomerId, Status, CreatedAtUtc DESC)
INCLUDE (TotalAmount, CurrencyCode);
```

**Benefit**

* Supports filtering by CustomerId + Status and sorting by CreatedAt without sort spill.
* INCLUDE avoids key lookups for listing columns.

**Trade-offs**

* Higher write cost on inserts/updates
* Larger index size

Clustered index choice:

* If `Id` (GUID) is random, clustered on GUID can fragment; use sequential GUIDs or cluster on `(CreatedAtUtc, Id)` if range queries dominate (tradeoff: FK joins by Id may cost more).

---

## 4) Execution Plan & Key Lookups

In the plan, a **Key Lookup** appears when SQL uses a nonclustered index to find rows but then must “look up” missing columns in the clustered index/heap.

How to remove:

* Add missing columns via `INCLUDE` in the nonclustered index
* Or change projection to only select indexed columns

Example fix:

```sql
CREATE INDEX IX_Orders_Customer_Status_CreatedAt
ON dbo.Orders (CustomerId, Status, CreatedAtUtc DESC)
INCLUDE (TotalAmount, CurrencyCode);
```

---

## 5) Optimistic Concurrency (rowversion + EF Core)

SQL:

```sql
ALTER TABLE dbo.Orders ADD RowVersion rowversion NOT NULL;
```

EF entity:

```csharp
public byte[] RowVersion { get; set; } = Array.Empty<byte>();
```

EF configuration:

```csharp
modelBuilder.Entity<Order>()
    .Property(x => x.RowVersion)
    .IsRowVersion()
    .IsConcurrencyToken();
```

Handling:

```csharp
try
{
    await db.SaveChangesAsync(ct);
}
catch (DbUpdateConcurrencyException)
{
    return Results.StatusCode(StatusCodes.Status412PreconditionFailed);
}
```

---

## 6) Deadlocks

Example scenario:

* Transaction A updates Orders row then OrderLineItems.
* Transaction B updates OrderLineItems then Orders row.
  Different lock ordering → deadlock.

Mitigations:

* Enforce consistent access order across code paths.
* Keep transactions short.
* Use `READ COMMITTED SNAPSHOT` to reduce reader/writer blocking where appropriate:

```sql
ALTER DATABASE OrderMgmt SET READ_COMMITTED_SNAPSHOT ON;
```

Lock hints only when justified (they can make things worse).

---

## 7) Window Functions — running total per customer

```sql
SELECT
    o.CustomerId,
    o.Id,
    o.CreatedAtUtc,
    o.TotalAmount,
    SUM(o.TotalAmount) OVER (
        PARTITION BY o.CustomerId
        ORDER BY o.CreatedAtUtc
        ROWS UNBOUNDED PRECEDING
    ) AS RunningTotal
FROM dbo.Orders o
ORDER BY o.CustomerId, o.CreatedAtUtc;
```

---

## 8) Partitioning Strategy

For millions of Orders, partition by `CreatedAtUtc` monthly:

* Partition function by month boundaries
* Partition scheme per filegroup
* Benefits: faster range scans, easy archival via partition switching

Archival:

* Switch old partition to an archive table (metadata-only operation) then backup/archive.

Tradeoffs:

* Operational complexity
* Must align indexes with partition key

---

## 9) Outbox Pattern

Minimal schema:

```sql
CREATE TABLE dbo.OutboxMessages (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    OccurredAtUtc DATETIME2 NOT NULL,
    Type NVARCHAR(200) NOT NULL,
    Payload NVARCHAR(MAX) NOT NULL,
    PublishedAtUtc DATETIME2 NULL,
    RetryCount INT NOT NULL DEFAULT 0
);

CREATE INDEX IX_Outbox_PublishedAt
ON dbo.OutboxMessages (PublishedAtUtc, OccurredAtUtc);
```

Atomic insert (same transaction as Order):

```sql
BEGIN TRAN;

INSERT INTO dbo.Orders (...) VALUES (...);

INSERT INTO dbo.OutboxMessages (Id, OccurredAtUtc, Type, Payload)
VALUES (NEWID(), SYSUTCDATETIME(), 'OrderCreated', @payloadJson);

COMMIT;
```

A separate dispatcher reads unprocessed outbox rows and publishes to RabbitMQ, then sets `PublishedAtUtc`.

---

## 10) Stored Procedure — Transaction Report

Returns detailed rows + summary rows.

```sql
CREATE OR ALTER PROCEDURE dbo.sp_GetTransactionReport
    @StartDate DATE,
    @EndDate DATE,
    @Status NVARCHAR(20) = NULL,
    @CustomerId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH Filtered AS (
        SELECT
            c.Name,
            c.Email,
            c.CountryCode,
            o.Id AS OrderId,
            o.Status,
            o.CreatedAtUtc,
            o.CurrencyCode,
            o.TotalAmount,
            li.ProductSku,
            li.Quantity,
            li.UnitPrice
        FROM dbo.Orders o
        INNER JOIN dbo.Customers c ON c.Id = o.CustomerId
        INNER JOIN dbo.OrderLineItems li ON li.OrderId = o.Id
        WHERE
            o.CreatedAtUtc >= @StartDate
            AND o.CreatedAtUtc < DATEADD(DAY, 1, @EndDate) -- inclusive end date
            AND (@CustomerId IS NULL OR o.CustomerId = @CustomerId)
            AND (@Status IS NULL OR o.Status = @Status)
    )
    -- Result set 1: detailed rows
    SELECT
        Name,
        Email,
        CountryCode,
        OrderId,
        Status,
        CreatedAtUtc AS CreatedAt,
        CurrencyCode,
        TotalAmount,
        ProductSku,
        Quantity,
        UnitPrice
    FROM Filtered
    ORDER BY CreatedAtUtc DESC, OrderId;

    -- Result set 2: summary
    SELECT
        COUNT(DISTINCT OrderId) AS TotalOrders,
        COALESCE(SUM(TotalAmount), 0) AS GrandTotalAmount
    FROM Filtered;
END
```

Notes:

* Inclusive end date handled via `< EndDate+1`.
* Uses `COUNT(DISTINCT OrderId)` because line items cause multiplicity.

---

