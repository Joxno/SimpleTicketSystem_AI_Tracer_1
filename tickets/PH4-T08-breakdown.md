# Configure DbContext Registration in Program.cs

## Ticket ID
PH4-T08

## Ticket Title
Register AppDbContext with Retry Policy and WAL Mode in ASP.NET Core DI Container

## Description & Scope

Register the `AppDbContext` in the ASP.NET Core dependency injection container within `Program.cs`. This registration must read the SQLite connection string from configuration, apply the custom retry policy from ServiceDefaults for transient "database locked" errors, and ensure the connection string includes WAL mode parameters (`Journal Mode=WAL`) for improved concurrent read performance. Additionally, ensure the `AppData/` directory exists before the application starts so that EF Core can create the database file on first run without path errors.

**In Scope:**
- Add required using directives to `Program.cs` for EF Core and ServiceDefaults namespaces
- Read the SQLite connection string from configuration (`ConnectionStrings:DefaultConnection`)
- Register `AppDbContext` in DI container using `AddDbContext<AppDbContext>()` with SQLite provider
- Apply the custom retry policy via `ExecutionStrategy` option referencing `RetryPolicyExtensions.CreateSqliteRetryingExecutionStrategy()`
- Ensure the AppData directory is created on startup before any DB access occurs
- Verify the application starts and can perform basic read/write operations against SQLite

**Out of Scope:**
- Adding EF Core NuGet packages (covered by PH4-T01)
- Creating AppDbContext class (covered by PH4-T02)
- Configuring TPH discriminator for steps (covered by PH4-T03)
- Configuring ticket relationships via fluent API (covered by PH4-T04)
- Configuring value generators for audit fields (covered by PH4-T05)
- Configuring indexes via fluent API (covered by PH4-T06)
- Creating initial migration (covered by PH4-T07)

## Implementation Steps

### Phase 1: Add Required Using Directives to Program.cs

- Step 1. Add the following using directives at the top of `SimpleTicketSystem.Api/Program.cs`:
  - `using Microsoft.EntityFrameworkCore;` — required for EF Core DI extension methods (`AddDbContext`, `UseSqlite`)
  - `using SimpleTicketSystem.ServiceDefaults;` — required to access `RetryPolicyExtensions.CreateSqliteRetryingExecutionStrategy()`
  - `using SimpleTicketSystem.Api.Models;` — required to reference the `AppDbContext` type

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Read Connection String from Configuration

- Step 2. In `SimpleTicketSystem.Api/Program.cs`, after `var builder = WebApplication.CreateBuilder(args);` and before `builder.Services.AddDbContext<...>()`, add code to read the connection string from configuration using `builder.Configuration.GetConnectionString("DefaultConnection")`. Use the null-coalescing operator with `throw new InvalidOperationException(...)` if the key is missing, providing a clear error message: `"Connection string 'DefaultConnection' not found in configuration."`

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Register AppDbContext with SQLite Provider and Retry Policy

- Step 3. In `SimpleTicketSystem.Api/Program.cs`, call `builder.Services.AddDbContext<AppDbContext>()` with a configuration lambda that chains the following options:
  - `.UseSqlite(connectionString)` — configure the SQLite provider with the connection string read in Step 2
  - `.ReplaceService<IExecutionStrategy, SqliteRetryingExecutionStrategy>()` — replace EF Core's default execution strategy with the custom retry policy from ServiceDefaults. Use `RetryPolicyExtensions.CreateSqliteRetryingExecutionStrategy()` to construct the strategy, but since `ReplaceService` expects a service type, register it via the `optionsAction` parameter of `AddDbContext` using `.UseSqlite(connectionString, sqliteOptions => { })` and then configure the execution strategy directly in the options builder.

  The registration code should look like:
  ```csharp
  var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
       ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

  builder.Services.AddDbContext<AppDbContext>(options =>
      options.UseSqlite(connectionString)
             .ReplaceService<IExecutionStrategy, SqliteRetryingExecutionStrategy>());
  ```

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, setup-dotnet-project

### Phase 4: Ensure AppData Directory Exists on Startup

- Step 4. In `SimpleTicketSystem.Api/Program.cs`, after building the application (`var app = builder.Build();`) but before `app.Run()`, add code to ensure the `AppData` directory exists. Use `Directory.CreateDirectory("AppData")` which is idempotent (creates if missing, no-op if it already exists). Place this line just before `app.Run()` to guarantee the directory is ready before any request triggers database access.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Verify Connection String Includes WAL Mode Parameters

- Step 5. Inspect `SimpleTicketSystem.Api/appsettings.json` and confirm that the connection string under `ConnectionStrings:DefaultConnection` includes the parameter `Journal Mode=WAL`. The expected format is `"Data Source=AppData/tickets.db;Mode=ReadWrite;Cache=Shared;Journal Mode=WAL"` as specified in the system design specification. If the key does not exist yet, note that it will be added by PH5-T01 (Configure appsettings.json Structure). For now, verify that if the key exists, it contains WAL mode parameters.

- Relevant Skills: csharp-code-style

### Phase 6: Build and Verify Application Starts Cleanly

- Step 6. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the project root directory and confirm zero compilation errors. Then run `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` to verify the application starts without runtime exceptions related to DbContext registration, missing connection strings, or directory creation failures. Check the console output for any EF Core warnings or errors during startup.

- Relevant Skills: setup-dotnet-project, csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Program.cs` and confirm it contains: (a) using directives for `Microsoft.EntityFrameworkCore`, `SimpleTicketSystem.ServiceDefaults`, and the Models namespace; (b) a call to `builder.Services.AddDbContext<AppDbContext>()` with `.UseSqlite()` and `.ReplaceService<IExecutionStrategy, SqliteRetryingExecutionStrategy>()`; (c) `Directory.CreateDirectory("AppData")` before `app.Run()`.
- Verification Step 2. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 3. Run `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and verify the application starts without exceptions. Check console output for clean startup with no EF Core configuration warnings or missing connection string errors.
- Verification Step 4. Confirm that the `AppData/` directory is created automatically on first run by inspecting the file system after starting the application once.

## Depends On
PH4-T07 (Create Initial EF Core Migration — migration must be scaffolded before registering DbContext, so that the model is fully configured), PH2-T04 (Implement EF Core Retry Policy — `SqliteRetryingExecutionStrategy` and `RetryPolicyExtensions` must exist in ServiceDefaults before they can be referenced)

## References
- [Microsoft Learn - DbContext Lifetime, Configuration, and Initialization](https://learn.microsoft.com/ef/core/dbcontext-configuration/#dbcontext-in-dependency-injection-for-aspnet-core) — Best practices for registering DbContext with DI in ASP.NET Core using `AddDbContext`.
- [Microsoft Learn - SQLite EF Core Provider](https://learn.microsoft.com/ef/core/providers/sqlite/) — Documentation for configuring the SQLite provider, connection strings, and WAL mode.
- [Microsoft Learn - Execution Strategies in EF Core](https://learn.microsoft.com/ef/core/querying/executing-queries/#execution-strategies) — Reference for replacing the default execution strategy using `ReplaceService<IExecutionStrategy>()`.
- [System Design Specification - Section 8: Data Persistence](system_design_specification.md#data-persistence) — Defines SQLite with WAL mode, connection string format (`Data Source=AppData/tickets.db;Mode=ReadWrite;Cache=Shared;Journal Mode=WAL`), and retry policy requirements.
- Consideration: The `ReplaceService<IExecutionStrategy, SqliteRetryingExecutionStrategy>()` call replaces EF Core's default execution strategy globally for this context. Code that uses explicit user-initiated transactions (`BeginTransactionAsync`) will not benefit from the automatic retry strategy and must instead wrap operations in `DbContext.Database.CreateExecutionStrategy().ExecuteAsync(...)`. This is important for the service layer implementation in Phase 6.
- Consideration: WAL mode (Write-Ahead Logging) allows concurrent readers during writes, significantly reducing "database locked" errors. The retry policy is a safety net, not a replacement for WAL mode. Both must be configured together for robust SQLite concurrency.
- Evaluation: Using `AddDbContext` (not `AddSqlite`) gives full control over the configuration chain including execution strategy replacement. The shortcut `AddSqlite<TContext>()` does not support all options and cannot configure custom execution strategies directly.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, Azure Aspire
