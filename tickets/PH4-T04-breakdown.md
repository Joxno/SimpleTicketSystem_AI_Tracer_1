# Configure Ticket Relationships

## Ticket ID
PH4-T04

## Ticket Title
Configure EF Core Fluent API Relationships for Ticket Entity Hierarchy

## Description & Scope

Add EF Core fluent API configuration in `AppDbContext.OnModelCreating()` to define all relationships between the `Ticket`, `Step`, and `TicketDependency` entities. This includes cascade delete behavior for Steps when a Ticket is deleted, and the many-to-many self-referencing dependency relationship between Tickets using the `TicketDependencies` junction table with a composite key.

**In Scope:**
- Add relationship configuration inside `OnModelCreating()` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`
- Configure cascade delete on Steps (one-to-many from Ticket) for both ImplementationSteps and ValidationSteps navigation properties
- Configure many-to-many self-referencing relationship between Tickets via the `TicketDependencies` junction table using `UsingEntity<TicketDependency>()`
- Configure composite primary key on `TicketDependency` entity (`SourceTicketId`, `TargetTicketId`)
- Validate that the EF Core model builds correctly with all relationships properly configured

**Out of Scope:**
- Configuring TPH discriminator for steps (covered by PH4-T03)
- Configuring value generators for audit fields (covered by PH4-T05)
- Configuring indexes via fluent API (covered by PH4-T06)
- Creating initial EF Core migration (covered by PH4-T07)

## Implementation Steps

### Phase 1: Configure Cascade Delete on Step Relationships

- Step 1. Open the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and locate the `OnModelCreating` override method where TPH discriminator configuration was added in PH4-T03.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Inside `OnModelCreating` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add fluent API configuration for the Ticket-to-ImplementationSteps one-to-many relationship with cascade delete enabled. This ensures that when a Ticket is deleted, all associated ImplementationStep rows are automatically removed from the Steps table:
  ```csharp
  modelBuilder.Entity<Ticket>()
      .HasMany(t => t.ImplementationSteps)
      .WithOne()
      .HasForeignKey(s => s.TicketId)
      .OnDelete(DeleteBehavior.Cascade);
  ```
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 3. Inside `OnModelCreating` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add fluent API configuration for the Ticket-to-ValidationSteps one-to-many relationship with cascade delete enabled. This mirrors the ImplementationSteps configuration and ensures ValidationStep rows are also deleted when their parent Ticket is removed:
  ```csharp
  modelBuilder.Entity<Ticket>()
      .HasMany(t => t.ValidationSteps)
      .WithOne()
      .HasForeignKey(s => s.TicketId)
      .OnDelete(DeleteBehavior.Cascade);
  ```
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Configure Many-to-Many Ticket Dependencies Relationship

- Step 4. Add the `Dependencies` navigation property to the `Ticket` entity class in `SimpleTicketSystem.Api/Models/Ticket.cs`. The current Ticket class is missing this property which is required for the many-to-many relationship configuration. Add the following line inside the `Ticket` class:
  ```csharp
  public List<TicketDependency> Dependencies { get; set; } = new();
  ```
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 5. Inside `OnModelCreating` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, configure the many-to-many self-referencing relationship between Tickets using the `TicketDependency` junction entity. This maps the dependency graph where a ticket can depend on other tickets:
  ```csharp
  modelBuilder.Entity<Ticket>()
      .HasMany(t => t.Dependencies)
      .WithMany(t => t.Dependencies)
      .UsingEntity<TicketDependency>(
          j => j.HasOne(typeof(Ticket))
               .WithMany()
               .HasForeignKey(d => d.TargetTicketId),
          j => j.HasOne(typeof(Ticket))
               .WithMany()
               .HasForeignKey(d => d.SourceTicketId));
  ```
  This configures `SourceTicketId` as the FK for the ticket that has a dependency, and `TargetTicketId` as the FK for the ticket being depended upon. The self-referencing nature means both ends of the relationship point to the same `Ticket` entity type.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Configure Composite Key on TicketDependency

- Step 6. Inside `OnModelCreating` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, configure the composite primary key for the `TicketDependency` entity using both `SourceTicketId` and `TargetTicketId`. Although data annotations (`[Key]`) are already present on these properties in `TicketDependency.cs`, explicitly configuring via fluent API ensures consistency and overrides any convention-based behavior:
  ```csharp
  modelBuilder.Entity<TicketDependency>()
      .HasKey(d => new { d.SourceTicketId, d.TargetTicketId });
  ```
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Validate EF Core Model Builds Correctly

- Step 7. Add a temporary verification block at the end of `OnModelCreating` to confirm all relationships are properly configured. Inspect the model for expected entity types and relationship counts:
  ```csharp
  var entityType = modelBuilder.Model.FindEntityType(typeof(Ticket));
  var relationships = entityType?.GetForeignKeys().ToList();
  // Expected: FKs for ImplementationSteps, ValidationSteps, and TicketDependency junction table
  System.Diagnostics.Debug.WriteLine($"Ticket has {relationships?.Count} foreign key relationships");
  ```
  Remove this verification code after confirming the model is correct to keep `OnModelCreating` clean.
- Relevant Skills: csharp-code-style

### Phase 5: Build Verification

- Step 8. Run the command `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the project root directory and confirm zero compilation errors. All relationship configuration should compile cleanly against the existing model classes in `SimpleTicketSystem.Api/Models/`.
- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings related to unresolved types or missing references in the relationship configuration.
- Verification Step 2. Inspect the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and verify that `OnModelCreating` contains: (a) cascade delete configuration for ImplementationSteps using `.HasMany(t => t.ImplementationSteps).WithOne().HasForeignKey(s => s.TicketId).OnDelete(DeleteBehavior.Cascade)`, (b) cascade delete configuration for ValidationSteps with the same pattern, (c) many-to-many self-referencing relationship using `.UsingEntity<TicketDependency>()` with correct foreign key mappings, and (d) composite key configuration for TicketDependency.
- Verification Step 3. Inspect `SimpleTicketSystem.Api/Models/Ticket.cs` and verify that the `Dependencies` navigation property (`List<TicketDependency>`) is present and initialized with `= new()`.
- Verification Step 4. Verify that the `TicketDependency` entity in `SimpleTicketSystem.Api/Models/TicketDependency.cs` has both `[Key]` attributes on `SourceTicketId` and `TargetTicketId`, and navigation properties `SourceTicket` and `TargetTicket` with corresponding `[ForeignKey]` annotations.

## Depends On
PH4-T03 (Configure TPH Discriminator for Steps — the discriminator configuration must be in place before adding relationship configuration to the same `OnModelCreating` method)

## References
- [Microsoft Learn - Many-to-many relationships](https://learn.microsoft.com/ef/core/modeling/relationships/many-to-many) - Official documentation for configuring many-to-many relationships including self-referencing patterns and junction entity configuration with `UsingEntity<T>()`.
- [Microsoft Learn - Cascade Delete](https://learn.microsoft.com/ef/core/saving/cascade-delete) - Documentation on cascade delete behavior; explains that `DeleteBehavior.Cascade` is the default for required relationships but should be configured explicitly for clarity.
- [System Design Specification - Section 4.3: TicketDependency Entity](system_design_specification.md#43-ticketdependency-entity-junction-table) - Defines the junction table entity with SourceTicketId and TargetTicketId forming a composite primary key.
- [System Design Specification - Section 8.2: Schema Design](system_design_specification.md#82-schema-design) - Notes on cascade delete for steps when ticket is deleted, and dependencies stored in junction table for efficient querying.
- Consideration: The many-to-many self-referencing relationship uses `UsingEntity<TicketDependency>()` with explicit foreign key configuration rather than relying on EF Core conventions. This is necessary because the FK property names (`SourceTicketId`, `TargetTicketId`) do not follow EF Core naming conventions, and we need precise control over which FK maps to which side of the relationship.
- Consideration: Cascade delete is configured for Steps but NOT for TicketDependencies. When a ticket is deleted, its step rows are cascade-deleted automatically. However, dependency rows referencing that ticket should also be cleaned up by EF Core's fixup behavior since the junction table foreign keys point to Tickets. The `TicketDependency` entity participates in two one-to-many relationships with Ticket (as Source and Target), both of which will cascade delete by default convention.
- Evaluation: Using an explicit junction entity class (`TicketDependency`) instead of a shared-type join entity allows direct querying of the dependency graph, which is important for circular dependency detection in the service layer (PH6-T05). The alternative approach using skip navigations without a junction class would make dependency queries more complex.

## Technology
C#, .NET 10, Entity Framework Core, SQLite, ASP.NET Core Minimal API, Fluent API
