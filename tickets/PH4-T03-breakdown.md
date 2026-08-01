# Configure TPH Discriminator for Steps

## Ticket ID
PH4-T03

## Ticket Title
Configure Table-Per-Hierarchy (TPH) Discriminator for Step Entity Inheritance

## Description & Scope

Add EF Core fluent API configuration in `AppDbContext.OnModelCreating()` to map the `Step` inheritance hierarchy (`ImplementationStep`, `ValidationStep`) using the table-per-hierarchy (TPH) pattern. The `StepType` column in the `Steps` table will serve as the discriminator, distinguishing between implementation steps and validation steps stored in the same physical table. This configuration ensures EF Core correctly materializes derived types when querying the `Steps` DbSet.

**In Scope:**
- Add TPH discriminator configuration inside `OnModelCreating()` in `SimpleTicketSystem.Api/Data/AppDbContext.cs`
- Map the existing `Step.StepType` property as the discriminator column
- Configure discriminator values for `ImplementationStep` and `ValidationStep` derived types
- Ensure EF Core model builds without errors

**Out of Scope:**
- Configuring ticket relationships (covered by PH4-T04)
- Configuring value generators for audit fields (covered by PH4-T05)
- Configuring indexes via fluent API (covered by PH4-T06)
- Creating initial EF Core migration (covered by PH4-T07)

## Implementation Steps

### Phase 1: Add TPH Discriminator Configuration to OnModelCreating

- Step 1. Open the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and locate the empty `OnModelCreating` override method stub added in PH4-T02.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Inside the `OnModelCreating` method body in `SimpleTicketSystem.Api/Data/AppDbContext.cs`, add the TPH discriminator configuration for the `Step` entity hierarchy using a fluent API chain. Configure the `StepType` property as the discriminator column and assign distinct string values to each derived type:
  ```csharp
  modelBuilder.Entity<Step>()
      .HasDiscriminator<string>(s => s.StepType)
      .HasValue<ImplementationStep>("Implementation")
      .HasValue<ValidationStep>("Validation");
  ```
  This maps the existing `Step.StepType` property as the discriminator. EF Core will use `"Implementation"` and `"Validation"` as the stored values in the database to identify each derived type at query time.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Verify Derived Types Are Registered with the Model

- Step 3. Ensure that `ImplementationStep` and `ValidationStep` are discoverable by EF Core. Since they inherit from `Step` (which has a DbSet), EF Core automatically discovers derived types in the same assembly. No additional `modelBuilder.Entity<>()` calls are required for the subclasses, but verify that both classes exist in `SimpleTicketSystem.Api/Models/` and compile without errors.
- Relevant Skills: csharp-code-style

### Phase 3: Validate EF Core Model Builds Correctly

- Step 4. Add a temporary verification block at the end of `OnModelCreating` to confirm the discriminator is properly configured. Call `modelBuilder.Model.GetEntityTypes()` and verify that it returns three entity types in the hierarchy: `Step`, `ImplementationStep`, and `ValidationStep`. This can be done with a simple assertion or debug log:
  ```csharp
  var stepTypes = modelBuilder.Model.GetEntityTypes()
      .Where(t => t.BaseType == null || t.BaseType.Name == "Step")
      .Select(t => t.Name)
      .ToList();
  // Expected: Step, ImplementationStep, ValidationStep
  ```
  Remove this verification code after confirming the model is correct to keep `OnModelCreating` clean.
- Relevant Skills: csharp-code-style

### Phase 4: Build Verification

- Step 5. Run the command `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the project root directory and confirm zero compilation errors. The TPH configuration should compile cleanly against the existing model classes in `SimpleTicketSystem.Api/Models/`.
- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings related to unresolved types or missing references in the TPH configuration.
- Verification Step 2. Inspect the file `SimpleTicketSystem.Api/Data/AppDbContext.cs` and verify that `OnModelCreating` contains: (a) a call to `modelBuilder.Entity<Step>()`, (b) `.HasDiscriminator<string>(s => s.StepType)` mapping the discriminator to the existing property, (c) `.HasValue<ImplementationStep>("Implementation")`, and (d) `.HasValue<ValidationStep>("Validation")`.
- Verification Step 3. Verify that the entity classes `ImplementationStep` and `ValidationStep` exist in `SimpleTicketSystem.Api/Models/` and inherit from `Step`, confirming EF Core can discover them automatically for TPH mapping.

## Depends On
PH4-T02 (Create AppDbContext — the DbContext with the empty `OnModelCreating` stub must exist before adding discriminator configuration)

## References
- [Microsoft Learn - Inheritance: Table-per-hierarchy and discriminator configuration](https://learn.microsoft.com/ef/core/modeling/inheritance#table-per-hierarchy-and-discriminator-configuration) - Official documentation for configuring TPH with `HasDiscriminator()` and `HasValue<T>()` in EF Core.
- [System Design Specification - Section 8: Data Persistence](system_design_specification.md#data-persistence) - Describes the TPH inheritance strategy for steps, where `ImplementationStep` and `ValidationStep` share the `Steps` table with a `StepType` discriminator column.
- Consideration: The `Step.StepType` property is used directly as the discriminator rather than creating a separate shadow property. This approach keeps the model explicit and inspectable, but means `StepType` cannot be null for valid rows since EF Core requires a recognized discriminator value for materialization.
- Evaluation: Using TPH (single table with discriminator) instead of TPT (separate tables per type) avoids JOIN queries when loading steps, which is important for performance given the expected data volume (< 100 concurrent users). The alternative TPC mapping is not yet stable in EF Core and was considered but rejected for simplicity.

## Technology
C#, .NET 10, Entity Framework Core, SQLite, ASP.NET Core Minimal API
