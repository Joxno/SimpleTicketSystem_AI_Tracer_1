# Create TicketDependency Entity

## Ticket ID
PH3-T04

## Ticket Title
Create TicketDependency Junction Table Entity in Api Project

## Description & Scope

Define the `TicketDependency` domain entity class that serves as a junction table for the many-to-many relationship between tickets. This entity enables efficient SQL-based dependency querying via standard joins, avoiding full-table scans and regex matching on comma-separated strings. The entity has two properties (`SourceTicketId`, `TargetTicketId`) forming a composite primary key, with foreign keys referencing `Tickets.Id`.

**In Scope:**
- Create `Models/TicketDependency.cs` in the `SimpleTicketSystem.Api` project with properties from SDS Section 4.3
- Define proper types and data annotations for the composite key (`[Key]` on both fields)
- Add foreign key annotations (`[ForeignKey]`) referencing the Ticket entity
- Ensure the class is ready for EF Core fluent API configuration in Phase 4

**Out of Scope:**
- DbContext configuration and relationship mapping (covered by PH4-T04)
- Service layer dependency validation logic (covered by Phase 6 tickets)
- DTO creation related to dependencies (covered by PH3-T05 through PH3-T09)

## Implementation Steps

### Phase 1: File Creation and Basic Structure

- Step 1. Ensure the directory `SimpleTicketSystem.Api/Models` exists (created in PH3-T01). If it does not exist, create it to hold domain entity classes following Clean Architecture conventions.
- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

- Step 2. Create a new file `SimpleTicketSystem.Api/Models/TicketDependency.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Models;` at the top of the file.
- Relevant Skills: csharp-code-style

### Phase 2: Property Definitions and Composite Key

- Step 3. In `SimpleTicketSystem.Api/Models/TicketDependency.cs`, define the source ticket property `public int SourceTicketId { get; set; }`. Add the `[Key]` data annotation from `System.ComponentModel.DataAnnotations` to mark this as part of the composite primary key. This represents the ticket that has a dependency (the dependent).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. In `SimpleTicketSystem.Api/Models/TicketDependency.cs`, define the target ticket property `public int TargetTicketId { get; set; }`. Add the `[Key]` data annotation from `System.ComponentModel.DataAnnotations` to mark this as part of the composite primary key. This represents the ticket being depended upon (the blocker).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Navigation Properties for EF Core Relationships

- Step 5. In `SimpleTicketSystem.Api/Models/TicketDependency.cs`, define the navigation property for the source ticket: `public Ticket SourceTicket { get; set; } = null!;`. Add the `[ForeignKey("SourceTicketId")]` data annotation to explicitly link this navigation to the foreign key column. Use `null!` as the default value since EF Core will populate this during queries, and the non-nullable reference type avoids warnings while acknowledging lazy loading behavior.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 6. In `SimpleTicketSystem.Api/Models/TicketDependency.cs`, define the navigation property for the target ticket: `public Ticket TargetTicket { get; set; } = null!;`. Add the `[ForeignKey("TargetTicketId")]` data annotation to explicitly link this navigation to the foreign key column. Use `null!` as the default value for the same reasons as SourceTicket.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Build Verification

- Step 7. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. The TicketDependency class references the `Ticket` type which should already exist from PH3-T01, so this build should succeed cleanly.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Models/TicketDependency.cs` and confirm that both properties (`SourceTicketId` as int, `TargetTicketId` as int) are present with `[Key]` data annotations applied to each, establishing the composite primary key as specified in SDS Section 4.3.
- Verification Step 2. Confirm that navigation properties `SourceTicket` and `TargetTicket` exist with type `Ticket`, each annotated with `[ForeignKey("SourceTicketId")]` and `[ForeignKey("TargetTicketId")]` respectively, matching the foreign key relationships defined in SDS Section 4.3.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.

## Depends On
PH3-T01 (Create Ticket Entity — the Ticket class must exist for navigation properties to compile)

## References
- [System Design Specification - Section 4.3: TicketDependency Entity](system_design_specification.md#43-ticketdependency-entity-junction-table) - Complete property definitions, types, and composite key specification for the junction table entity.
- [System Design Specification - Section 8.2: Schema Design](system_design_specification.md#82-schema-design) - SQLite schema with TicketDependencies table definition; CASCADE delete on SourceTicketId; index on TargetTicketId.
- [System Design Specification - Section 11.2: Dependency Rules & Junction Table](system_design_specification.md#112-dependency-rules-junction-table) - Explains why a junction table is used instead of comma-separated strings, and how it enables efficient SQL joins for dependency graph traversal.
- Consideration: The `[Key]` data annotation on both `SourceTicketId` and `TargetTicketId` establishes the composite primary key at the model level. However, EF Core fluent API configuration in PH4-T04 will also define this via `HasKey()`, which takes precedence. The data annotations serve as documentation and a safety net if fluent API is not applied.
- Evaluation: Using a dedicated junction table entity (`TicketDependency`) rather than storing dependencies as comma-separated strings enables efficient SQL joins for dependency graph traversal, circular dependency detection, and reverse lookups (finding tickets that depend on X). This follows design decision #3 from the implementation plan.

## Technology
C#, .NET 10, Entity Framework Core, Domain Models, Clean Architecture, Data Annotations
