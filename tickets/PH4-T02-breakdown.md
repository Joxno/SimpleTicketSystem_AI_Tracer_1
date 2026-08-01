# Create AppDbContext

## Ticket ID
PH4-T02

## Ticket Title
Create AppDbContext with DbSets for Ticket, Step, and TicketDependency Entities

## Description & Scope

Define the `AppDbContext` class in the `SimpleTicketSystem.Api` project that inherits from `Microsoft.EntityFrameworkCore.DbContext`. This context will expose `DbSet<T>` properties for the core domain entities (`Ticket`, `Step`, `TicketDependency`) and accept a `DbContextOptions<AppDbContext>` parameter via constructor injection. This is the foundational data access layer component that enables EF Core to query and persist ticket data to SQLite.

**In Scope:**
- Create `AppDbContext` class in `SimpleTicketSystem.Api/Data/AppDbContext.cs`
- Define `DbSet<Ticket>`, `DbSet<Step>`, and `DbSet<TicketDependency>` properties
- Add constructor accepting `DbContextOptions<AppDbContext>` for DI compatibility
- Ensure the context compiles cleanly with existing model classes

**Out of Scope:**
- Configuring TPH discriminator for steps (covered by PH4-T03)
- Configuring ticket relationships via fluent API (covered by PH4-T04)
- Configuring value generators for audit fields (covered by PH4-T05)
- Configuring indexes via fluent API (covered by PH4-T06)
- Creating initial EF Core migration (covered by PH4-T07)
- Registering DbContext in Program.cs (covered by PH4-T08)

## Implementation Steps

### Phase 1: Create AppDbContext File and Class Skeleton

- Step 1. Create the directory `SimpleTicketSystem.Api/Data/` if it does not already exist. This directory will hold all data access layer files following the recommended project structure from SDS section 13.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Create a new file `SimpleTicketSystem.Api/Data/AppDbContext.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Data;` at the top of the file to match the project's naming convention.
- Relevant Skills: csharp-code-style

- Step 3. In `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add the required using directives: `using Microsoft.EntityFrameworkCore;` for the base DbContext class, and `using SimpleTicketSystem.Api.Models;` to reference the existing domain entity classes (`Ticket`, `Step`, `TicketDependency`).
- Relevant Skills: csharp-code-style

### Phase 2: Define AppDbContext Class with DbSets

- Step 4. In `SimpleTicketSystem.Api/Data/AppDbContext.cs`, declare the class `public class AppDbContext : DbContext`. Add a doc comment above the class describing its purpose as the primary EF Core context for the SimpleTicketSystem database.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 5. Inside the `AppDbContext` class, add the public DbSet properties for each entity type:
  - `public DbSet<Ticket> Tickets => Set<Ticket>();`
  - `public DbSet<Step> Steps => Set<Step>();`
  - `public DbSet<TicketDependency> TicketDependencies => Set<TicketDependency>();`
  Use expression-bodied properties with `Set<T>()` as the recommended EF Core pattern for DbSet exposure.
- Relevant Skills: csharp-code-style

### Phase 3: Add Constructor with DbContextOptions Parameter

- Step 6. Inside the `AppDbContext` class, add a constructor that accepts `DbContextOptions<AppDbContext>` and passes it to the base class: `public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }`. This enables dependency injection registration via `AddDbContext<AppDbContext>()` in Program.cs (to be done in PH4-T08).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Add Empty OnModelCreating Override Stub

- Step 7. Add an empty override of `OnModelCreating` to the `AppDbContext` class: `protected override void OnModelCreating(ModelBuilder modelBuilder) { }`. This method will be populated with fluent API configuration in subsequent tickets (PH4-T03 through PH4-T06). Including it now ensures the context is structurally complete and ready for incremental configuration.
- Relevant Skills: csharp-code-style

### Phase 5: Build Verification

- Step 8. Run the command `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the project root directory and confirm zero compilation errors. The AppDbContext should compile successfully against the existing model classes in `SimpleTicketSystem.Api/Models/`.
- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings related to missing references or unresolved types.
- Verification Step 2. Inspect the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and verify it contains: (a) the correct namespace, (b) inherits from `DbContext`, (c) three DbSet properties for Ticket, Step, and TicketDependency, (d) a constructor accepting `DbContextOptions<AppDbContext>`, and (e) an empty `OnModelCreating` override.
- Verification Step 3. Verify that the model classes referenced by AppDbContext (`Ticket`, `Step`, `TicketDependency`) exist in `SimpleTicketSystem.Api/Models/` and compile without issues, confirming the DbContext can resolve all entity types at build time.

## Depends On
PH4-T01 (Add EF Core SQLite NuGet Packages — packages must be restored before defining the DbContext)

## References
- [Microsoft Learn - Define a Database Context](https://learn.microsoft.com/ef/core/dbcontext/usage/) - Official documentation for creating and configuring DbContext in EF Core.
- [Microsoft Learn - DbSet Properties](https://learn.microsoft.com/ef/core/modeling/entities/#dbset-properties) - Best practices for exposing DbSets using `Set<T>()` expression-bodied properties.
- [System Design Specification - Section 8: Data Persistence](system_design_specification.md#data-persistence) - Describes SQLite with WAL mode, TPH inheritance for steps, and the schema design including Tickets, Steps, and TicketDependencies tables.
- Consideration: The `OnModelCreating` method is intentionally left empty at this stage. Subsequent tickets (PH4-T03 through PH4-T06) will incrementally add fluent API configuration. This approach keeps each change small, testable, and independently verifiable.
- Evaluation: Using expression-bodied properties (`=> Set<T>()`) for DbSets follows EF Core best practices by avoiding unnecessary backing fields and keeping the context class clean. Alternative approaches like auto-properties or private fields are functionally equivalent but less idiomatic.

## Technology
C#, .NET 10, Entity Framework Core, SQLite, ASP.NET Core Minimal API
