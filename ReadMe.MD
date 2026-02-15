---

# OrderMgmt – Senior Full Stack Take-Home

## Overview

OrderMgmt is a full-stack order management system built with:

* **.NET 10 Web API**
* **Entity Framework Core (SQL Server)**
* **RabbitMQ (event-driven processing)**
* **Worker Service (background processing)**
* **React + Vite + Mantine frontend**
* **JWT authentication with policy-based authorization**
* **Docker Compose orchestration**

The system supports:

* Customer creation & listing
* Order creation & listing (paged, filtered)
* Order details with line items
* Status transitions with concurrency control (ETag)
* Idempotent status updates
* Event-driven order fulfillment via RabbitMQ
* Retry + dead-letter handling
* Role/policy-based authorization

---

# Architecture

```
Web (React)
   ↓
API (.NET 10)
   ↓
SQL Server
   ↓
RabbitMQ
   ↓
Worker (.NET BackgroundService)
   ↓
SQL Server (ProcessedMessages)
```

### Flow

1. User creates order → API saves to DB
2. API publishes `OrderCreated` event
3. Worker consumes event
4. Worker simulates allocation and transitions order → `Fulfilled`
5. Retry/backoff + DLQ if processing fails

---

# Tech Stack

| Layer     | Technology             |
| --------- | ---------------------- |
| Backend   | .NET 10                |
| ORM       | EF Core                |
| Database  | SQL Server             |
| Messaging | RabbitMQ               |
| Frontend  | React + Vite + Mantine |
| Auth      | JWT (policy-based)     |
| DevOps    | Docker Compose         |
| Testing   | xUnit                  |

---

# Setup Instructions

## Option 1 — Docker (Recommended)

```bash
docker compose up --build
```

Services:

* API → [https://localhost:7069](https://localhost:7069)
* Web → [http://localhost:5173](http://localhost:5173)
* SQL Server → localhost:1433
* RabbitMQ → [http://localhost:15672](http://localhost:15672) (guest/guest)
* Worker → background service

---

## Option 2 — Local Development

### 1. Start SQL Server

Either local SQL Server or Docker container.

### 2. Start RabbitMQ

```bash
docker run -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

### 3. Run migrations

API:

```bash
dotnet ef database update -p src/Api/Api.csproj -s src/Api/Api.csproj
```

Worker:

```bash
dotnet ef database update -p src/Worker/Worker.csproj -s src/Worker/Worker.csproj
```

### 4. Run services

```bash
dotnet run --project src/Api
dotnet run --project src/Worker
```

Frontend:

```bash
cd src/Web
npm install
npm run dev
```

---

# Authentication & Authorization

## JWT

A dev token endpoint is provided:

```
POST /api/auth/dev-token?role=Admin
```

The token includes:

* `role`
* `permissions` (Orders.Read, Orders.Write, Orders.Admin, etc.)

## Policies

Policies are enforced via `IAuthorizationRequirement`.

Example:

```csharp
[Authorize(Policy = "Orders.Admin")]
```

Policies:

* Orders.Read
* Orders.Write
* Orders.Admin
* Customers.Read
* Customers.Write

---

# Order Status Lifecycle

```
Pending → Paid → Fulfilled
         ↓
       Cancelled
```

Status updates:

```
PUT /api/orders/{id}/status
```

Requires:

* `If-Match` header (ETag)
* `Idempotency-Key` header

---

# Concurrency Control

Each order includes:

* `RowVersion` (byte[])
* ETag header
* If-Match validation

If ETag mismatch:

```
412 Precondition Failed
```

---

# Idempotency

`Idempotency-Key` header is stored with:

* Route
* Response body
* Status code

Duplicate requests return the original stored response.

---

# Messaging & Worker

## Event Published

```
OrderCreatedEvent
```

Fields:

* OrderId
* CustomerId
* CurrencyCode
* TotalAmount
* CreatedAtUtc

## Worker Processing

* Consumes from durable queue
* Prefetch enabled
* Retry queue with TTL
* MaxRetries
* Dead-letter queue

After successful processing:

* Marks message as processed (ProcessedMessages table)
* Transitions order to `Fulfilled`

---

# Database

## API Migrations

InitialCreate:

* Customers
* Orders
* OrderLineItems
* Indexes
* Foreign keys

Evolution migration:

* RowVersion on Orders

Generate SQL script:

```bash
dotnet ef migrations script -p src/Api/Api.csproj -s src/Api/Api.csproj -o migrations.sql
```

---

# Zero-Downtime Migration Strategy

1. Additive changes only (new columns nullable)
2. Deploy app version compatible with both schemas
3. Backfill data if required
4. Make column required in subsequent release

Rollback:

* Revert application
* Run previous migration script

---

# Health Checks

```
GET /healthz
GET /ready
```

Ready checks:

* SQL connectivity
* RabbitMQ connectivity

---

# Pagination & Filtering

```
GET /api/orders?page=1&pageSize=20&status=1&customerId=...
```

Constraints:

* pageSize ≤ 100

---

# Frontend Features

* Customers list + create
* Orders list (paged, filter, sort)
* Order details
* Status transitions
* Dev token generation
* Dark theme
* Loading & error states

---

# Testing

## Backend

```bash
dotnet test
```

Coverage includes:

* Status transitions
* Validation rules
* Idempotency behavior

---

# Postman Collection

Import:

```
postman_collection.json
```

Flow:

1. Get Dev Token
2. Create Customer
3. Create Order
4. Update Status

---

# Tradeoffs & Design Decisions

* Worker updates DB directly (simpler for take-home)
* No full Outbox implementation (documented as future enhancement)
* Policy-based auth over role-only auth
* Retry via dead-letter + TTL instead of exponential backoff plugin
* EF migrations over raw SQL

---

# Future Improvements

* Outbox pattern for guaranteed delivery
* Distributed tracing
* Metrics (Prometheus)
* Refresh tokens
* Swagger auth UI enhancements
* SWR caching on frontend
* CI pipeline with migration validation container

---

# Submission Notes

Repository includes:

* Source code
* Docker compose
* EF migrations
* SQL migration script
* Postman collection
* README
* ANSWERS.md

---
