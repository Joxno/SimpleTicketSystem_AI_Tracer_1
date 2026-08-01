# Configure Indexes via Fluent API

## Ticket ID
PH4-T06

## Ticket Title
Configure Database Indexes for Query Performance Using EF Core Fluent API

## Description & Scope

Add database indexes to the `AppDbContext` using EF Core fluent API configuration to optimize query performance on frequently filtered and joined columns. Three indexes are defined in the system design specification: one on `Steps.TicketId` for step lookups by ticket, one on `Tickets.Status` for status-based filtering, and one on `TicketDependencies.TargetTicketId` for dependency traversal queries. These indexes are applied via fluent API so they propagate into EF Core migrations automatically.

**In Scope:**
- Add index configuration for `Steps.TicketId` in `OnModelCreating`
- Add index configuration for `Tickets.Status` in `OnModelCreating`
- Add index configuration for `TicketDependencies.TargetTicketId` in `OnModelCreating`
- Verify that the indexes appear correctly in a new EF Core migration

**Out of Scope:**
- Creating or running the initial migration (covered by PH4-T07)
- Configuring TPH discriminator for steps (covered by PH4-T03)
- Configuring ticket relationships via fluent API (covered by PH4-T04)
- Configuring value generators for audit fields (covered by PH4-T05)
- Registering DbContext in Program.cs (covered by PH4-T08)

## Implementation Steps

### Phase 1: Add Index Configuration to OnModelCreating

- Step 1. Open the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and locate the `OnModelCreating` override method where TPH discriminator, relationship configuration, and value generator configuration were added in previous tickets (PH4-T03 through PH4-T05).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Inside `OnModelCreating` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add fluent API index configuration for the `Steps.TicketId` column. This index optimizes queries that load all steps for a given ticket (e.g., eager loading with `.Include(t => t.ImplementationSteps)`):
  ```csharp
  modelBuilder.Entity<Step>()
      .HasIndex(s => s.TicketId)
      .HasDatabaseName("IX_Steps_TicketId");
  ```
  Using `HasDatabaseName` ensures the generated index name matches the schema defined in the system design specification, making migration review and database inspection straightforward.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 3. Inside `OnModelCreating` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add fluent API index configuration for the `Tickets.Status` column. This index optimizes list queries that filter by status (e.g., `GET /api/tickets?status=Draft`):
  ```csharp
  modelBuilder.Entity<Ticket>()
      .HasIndex(t => t.Status)
      .HasDatabaseName("IX_Tickets_Status");
  ```
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. Inside `OnModelCreating` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add fluent API index configuration for the `TicketDependencies.TargetTicketId` column. This index optimizes queries that find all tickets depending on a given ticket (used by delete validation and circular dependency detection):
  ```csharp
  modelBuilder.Entity<TicketDependency>()
      .HasIndex(d => d.TargetTicketId)
      .HasDatabaseName("IX_TicketDependencies_Target");
  ```
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Verify OnModelCreating Method Structure

- Step 5. Review the complete `OnModelCreating` method in `SimpleTicketSystem.Api/Data/AppDbContext.cs` to confirm it contains all configuration added so far: (a) TPH discriminator for steps from PH4-T03, (b) relationship configuration from PH4-T04, (c) CreatedAt default value configuration from PH4-T05, and (d) the three index configurations from this ticket. Ensure each configuration block is clearly separated with a blank line or comment for readability.
- Relevant Skills: csharp-code-style

### Phase 3: Build Verification

- Step 6. Run the command `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the project root directory and confirm zero compilation errors. The updated AppDbContext with index configuration should compile cleanly against the existing model classes in `SimpleTicketSystem.Api/Models/`.
- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings related to missing references or unresolved types in the index configuration.
- Verification Step 2. Inspect the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and verify it contains three `HasIndex()` calls within `OnModelCreating`: (a) an index on `Step.TicketId` named `IX_Steps_TicketId`, (b) an index on `Ticket.Status` named `IX_Tickets_Status`, and (c) an index on `TicketDependency.TargetTicketId` named `IX_TicketDependencies_Target`.
- Verification Step 3. Run `dotnet ef migrations add AddIndexes --output-dir Data/Migrations` from the `SimpleTicketSystem.Api` directory to generate a migration that includes the three `CREATE INDEX` statements. Inspect the generated migration file and confirm it contains `migrationBuilder.CreateIndex()` calls for all three indexes with the correct names and column mappings.

## Depends On
PH4-T05 (Configure Value Generators for Audit Fields — value generator configuration must be in place before adding index configuration to the same `OnModelCreating` method)

## References
- [Microsoft Learn - Indexes](https://learn.microsoft.com/ef/core/modeling/indexes) - Official documentation for configuring database indexes using EF Core fluent API, including naming conventions and composite indexes.
- [System Design Specification - Section 4: Database Schema](system_design_specification.md#database-schema) - Defines the three required indexes: `IX_Steps_TicketId`, `IX_Tickets_Status`, and `IX_TicketDependencies_Target`.
- Consideration: Index names are explicitly set using `HasDatabaseName()` to match the schema defined in the system design specification. This makes it easier to review migrations, inspect the database directly, and troubleshoot query performance issues by name.
- Consideration: SQLite does not support concurrent writes, but indexes still improve read performance significantly for filtering and join operations. With WAL mode enabled (configured in PH4-T08), readers can access indexed data concurrently with a single writer, maximizing the benefit of these indexes.
- Evaluation: Three indexes were selected based on the most common query patterns: (1) loading steps by ticket ID during eager-loaded detail queries, (2) filtering tickets by status in list endpoints, and (3) finding dependent tickets for delete validation and circular dependency detection. Additional indexes (e.g., on `Ticket.Name` for search) were considered but deferred since SQLite full-text search or LIKE queries may require FTS5 extensions, which is out of scope for this phase.

## Technology
C#, .NET 10, Entity Framework Core, SQLite, ASP.NET Core Minimal API
