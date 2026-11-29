# Schedular — Backend Sync & Scheduling Service

A fault-tolerant **ASP.NET Core (.NET 10)** background task scheduler and data synchronization service. It periodically ingests incremental data from an external REST API via an internal Hangfire worker, persists records to **SQL Server LocalDB** using **ADO.NET** stored procedures and exposes standardized, paginated read endpoints.

---

## Tech Stack

* **Framework:** ASP.NET Core (.NET 10)
* **Data Access:** ADO.NET (`Microsoft.Data.SqlClient`) + SQL Server LocalDB
* **Background Jobs:** Hangfire (SQL Server storage)
* **Caching:** Redis (`Microsoft.Extensions.Caching.StackExchangeRedis`)
* **Resilience:** `Microsoft.Extensions.Http.Resilience` (Polly retries, circuit breaker, timeouts)
* **Logging:** Serilog (date-wise structured file logging)
* **API Documentation:** Swashbuckle / Swagger (Development only)

---

## Key Features

* **Internal-Only Sync Execution:** Data synchronization is isolated inside `IInternalSyncWorker` (`InternalSyncWorker`) and executed exclusively by Hangfire—no public HTTP endpoint can trigger a sync.
* **Incremental (Delta) Syncing:** Tracks the highest synced `ExternalId` watermark and requests only new records (`?_start={lastSyncedId}`) to avoid redundant downloads and writes.
* **Fault Tolerance:**
  * **HTTP Resilience:** Standard resilience handler with exponential backoff + jitter (3 retries), circuit breaker (50% failure ratio over 30s), 10s attempt timeout, and 45s total request timeout.
  * **Job Safety:** `[DisableConcurrentExecution]` prevents overlapping cron runs, and `[AutomaticRetry]` enforces controlled retry delays (`30s`, `60s`, `120s`).
  * **Graceful Cache Degradation:** Redis read/write/invalidation failures log warnings and fall back to SQL Server without breaking requests or failing background jobs.
  * **Transactional Writes:** Batch upserts execute inside a `SqlTransaction` so partial writes roll back cleanly on failure.
  * **Global Exception Handling:** `IExceptionHandler` catches unhandled exceptions and returns a consistent `ApiResponse<object>` payload.
* **Standardized Response Contracts:** All endpoints return generic `ApiResponse<T>` and `PagedResult<T>` envelopes.

---

## Project Structure

```text
Schedular/
├── Controllers/
│   └── SyncController.cs          # Read-only paginated API endpoints
├── Data/
│   ├── IDbConnectionFactory.cs    # SQL connection factory abstraction
│   └── DbConnectionFactory.cs
├── Middleware/
│   └── GlobalExceptionHandler.cs  # Centralized error handling
├── Models/
│   ├── ApiResponse.cs             # Generic ApiResponse<T> & PagedResult<T>
│   └── ExternalPostDto.cs         # Post DTO
├── Repo/
│   ├── IExternalPostRepo.cs       # Data access contract
│   └── ExternalPostRepo.cs        # ADO.NET stored procedure implementation
├── Services/
│   ├── ISyncService.cs            # Query service contract
│   ├── SyncServices.cs            # Paged & cached read logic
│   ├── IInternalSyncWorker.cs     # Internal background worker contract
│   └── InternalSyncWorker.cs      # Hangfire delta-sync worker
├── Program.cs                     # DI, Hangfire, Resilience, CORS & pipeline setup
└── appsettings.json               # Connection strings & job configuration
