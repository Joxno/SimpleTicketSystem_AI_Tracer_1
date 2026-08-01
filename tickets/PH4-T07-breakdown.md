# Create Initial EF Core Migration

## Ticket ID
PH4-T07

## Ticket Title
Create and Verify the Initial EF Core Migration for SQLite Database Schema

## Description & Scope

Generate the initial Entity Framework Core migration (`InitialCreate`) that captures the complete database schema defined by `AppDbContext`. This migration encodes all entity configurations established in previous tickets: TPH discriminator for steps, ticket relationships with cascade deletes and composite keys, value generators for audit fields, and performance indexes. The generated migration will be applied to create the SQLite database on first run.

**In Scope:**
- Run `dotnet ef migrations add InitialCreate` from the Api project directory
- Verify that migration files are scaffolded correctly in a `Migrations/` output directory
- Inspect the generated migration `Up()` method for correctness (tables, columns, constraints, indexes)
- Apply the migration against an empty database using `dotnet ef database update` and verify clean execution
- Confirm the SQLite database file is created with correct schema

**Out of Scope:**
- Adding EF Core NuGet packages (covered by PH4-T01)
- Creating AppDbContext (covered by PH4-T02)
- Configuring TPH discriminator for steps (covered by PH4-T03)
- Configuring ticket relationships via fluent API (covered by PH4-T04)
- Configuring value generators for audit fields (covered by PH4-T05)
- Configuring indexes via fluent API (covered by PH4-T06)
- Registering DbContext in Program.cs with retry policy and WAL mode (covered by PH4-T08)

## Implementation Steps

### Phase 1: Scaffold the Initial Migration

- Step 1. Open a terminal at the project root directory `g:/AI_Projects/SimpleTicketSystem`. Navigate to the Api project directory by running `cd SimpleTicketSystem.Api`. Then execute the command `dotnet ef migrations add InitialCreate --output-dir Data/Migrations` to scaffold the initial migration. The `--output-dir Data/Migrations` flag places migration files under a `Data/` folder alongside the DbContext, following Clean Architecture conventions. EF Core will compare the current model (from AppDbContext and its `OnModelCreating` configuration) against any existing snapshot, generate the migration class with timestamp-prefixed filename, and create a model snapshot file.

- Relevant Skills: setup-dotnet-project, csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Verify Migration Files Were Generated

- Step 2. Inspect the directory `SimpleTicketSystem.Api/Data/Migrations/` and confirm two files were created: (a) a migration class file named `<timestamp>_InitialCreate.cs`, and (b) a model snapshot file named `AppDbContextModelSnapshot.cs`. The presence of both files indicates successful scaffolding.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 3: Inspect Migration Up Method for Correctness

- Step 3. Open the generated migration file `SimpleTicketSystem.Api/Data/Migrations/<timestamp>_InitialCreate.cs` and inspect the `Up(MigrationBuilder migrationBuilder)` method. Verify it contains the following schema elements in order:
  - `migrationBuilder.CreateTable("Tickets")` with columns: Id (int, PK), Status (string), Name (string), Description (string?), CreatedAt (DateTimeOffset), UpdatedAt (DateTimeOffset)
  - `migrationBuilder.CreateTable("Steps")` with columns: Id (int, PK), TicketId (int FK), Content (string), RequiredSkills (string?), StepType (string discriminator)
  - `migrationBuilder.CreateTable("TicketDependencies")` with columns: SourceTicketId (int FK), TargetTicketId (int FK), and a composite primary key on both fields
  - `migrationBuilder.CreateIndex()` calls for the three indexes: `IX_Steps_TicketId`, `IX_Tickets_Status`, `IX_TicketDependencies_Target`
  - Foreign key constraints linking Steps to Tickets and TicketDependencies to Tickets on both sides

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Build Verification After Migration Generation

- Step 4. Run the command `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the project root directory and confirm zero compilation errors. The newly generated migration files must compile cleanly against the existing model classes in `SimpleTicketSystem.Api/Models/`.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 5: Apply Migration Against Empty Database

- Step 5. From the project root directory, run the command `dotnet ef database update --connection "Data Source=AppData/simpleticket.db"` from within the `SimpleTicketSystem.Api` directory context (use `cd SimpleTicketSystem.Api && dotnet ef database update --connection "Data Source=../AppData/simpleticket.db"` or equivalent). This applies the InitialCreate migration to a fresh SQLite database, creating all tables, indexes, and constraints. Verify the command completes without errors and reports that the migration was applied successfully.

- Relevant Skills: setup-dotnet-project, best-practices-dotnet-web-api

### Phase 6: Clean Up Test Database File

- Step 6. After verifying the migration applies cleanly, remove the test database file created in Step 5 by deleting `SimpleTicketSystem.Api/AppData/simpleticket.db` (and any associated `-wal` and `-shm` files). This ensures the application starts with a truly empty database on its first real run, allowing the auto-creation logic in Program.cs to handle initial database provisioning.

- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Data/Migrations/` contains two files: (a) `<timestamp>_InitialCreate.cs` and (b) `AppDbContextModelSnapshot.cs`. Both must exist for the migration to be functional.
- Verification Step 2. Inspect the `Up()` method in the generated migration file and verify it creates three tables (`Tickets`, `Steps`, `TicketDependencies`) with correct columns, a composite primary key on `TicketDependencies`, foreign key constraints with cascade delete on Steps, and three named indexes matching the schema specification.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors including in the migration files under `Data/Migrations/`.
- Verification Step 4. Run `cd SimpleTicketSystem.Api && dotnet ef database update --connection "Data Source=../AppData/simpleticket.db"` and verify the command reports successful application of the InitialCreate migration with no SQLite errors (e.g., schema conflicts, missing columns).

## Depends On
PH4-T06 (Configure Indexes via Fluent API — index configuration must be in place before scaffolding the migration, so that indexes are included in the generated migration code)

## References
- [Microsoft Learn - Migrations in EF Core](https://learn.microsoft.com/ef/core/managing-schemas/migrations/) - Official documentation for creating and applying migrations using `dotnet ef migrations add` and `dotnet ef database update`.
- [Microsoft Learn - dotnet ef CLI Tooling](https://learn.microsoft.com/ef/core/cli/dotnet) - Reference for EF Core CLI commands including migration scaffolding, output directory configuration, and connection string overrides.
- [System Design Specification - Section 4: Database Schema](system_design_specification.md#domain-entities--dtos) - Defines the entity structure (Ticket, Step, TicketDependency) that this migration must encode.
- Consideration: SQLite has limited ALTER TABLE support. Since this is the initial migration creating all tables from scratch, there are no schema change limitations to worry about. However, any future migrations modifying existing columns may require manual table rebuilds in the migration code.
- Consideration: The `--output-dir Data/Migrations` flag ensures migration files live alongside the DbContext under a `Data/` folder, maintaining project structure consistency. Without this flag, EF Core defaults to a top-level `Migrations/` directory which would break the Clean Architecture layout.
- Evaluation: A single initial migration (`InitialCreate`) is preferred over multiple incremental migrations at this stage because all entity configurations are finalized before scaffolding (PH4-T02 through PH4-T06). This avoids unnecessary migration churn and simplifies the migration history for a greenfield project.

## Technology
C#, .NET 10, Entity Framework Core, SQLite, ASP.NET Core Minimal API
