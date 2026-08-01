# Create ImplementationStep and ValidationStep Entities

## Ticket ID
PH3-T03

## Ticket Title
Create ImplementationStep and ValidationStep Derived Entities for EF Core TPH Discrimination in Api Project

## Description & Scope

Define `ImplementationStep` and `ValidationStep` entity classes that derive from the abstract `Step` base class (created in PH3-T02). These derived types enable EF Core's Table-Per-Hierarchy (TPH) inheritance mapping, where both step types are stored in a single `Steps` table differentiated by the `StepType` discriminator column. This follows SDS Section 4.2 and design decision #4 of the implementation plan.

**In Scope:**
- Create `Models/ImplementationStep.cs` in the `SimpleTicketSystem.Api` project deriving from `Step`
- Create `Models/ValidationStep.cs` in the `SimpleTicketSystem.Api` project deriving from `Step`
- Both classes are simple, property-less subclasses that exist solely to provide type discrimination for EF Core TPH mapping
- Verify both classes compile correctly as subclasses of `Step`

**Out of Scope:**
- Adding additional properties beyond what is inherited from `Step` — these derived types do not introduce new fields
- DbContext configuration for TPH mapping (covered by PH4-T03)
- Step base entity definition (covered by PH3-T02)
- DTO creation (covered by PH3-T05 through PH3-T09)

## Implementation Steps

### Phase 1: Create ImplementationStep Entity

- Step 1. Create the file `SimpleTicketSystem.Api/Models/ImplementationStep.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Models;` at the top of the file, using the same `Models` directory created in PH3-T01.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. In `SimpleTicketSystem.Api/Models/ImplementationStep.cs`, declare the class as `public class ImplementationStep : Step`. This class inherits all properties from the abstract `Step` base class (`Id`, `TicketId`, `Content`, `RequiredSkills`, `StepType`) and does not define any additional properties of its own. Its sole purpose is to provide a concrete type for EF Core TPH discrimination, where instances of this type will have their `StepType` discriminator automatically set by EF Core during save operations.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Create ValidationStep Entity

- Step 3. Create the file `SimpleTicketSystem.Api/Models/ValidationStep.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Models;` at the top of the file, using the same `Models` directory.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. In `SimpleTicketSystem.Api/Models/ValidationStep.cs`, declare the class as `public class ValidationStep : Step`. This class inherits all properties from the abstract `Step` base class and does not define any additional properties of its own. Its sole purpose is to provide a concrete type for EF Core TPH discrimination, where instances of this type will have their `StepType` discriminator automatically set by EF Core during save operations.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build Verification

- Step 5. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. Both derived classes only reference the `Step` base class (defined in PH3-T02) which uses primitive types, so they should compile cleanly without needing other domain entities to be present first.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Models/ImplementationStep.cs` and confirm that the class is declared as `public class ImplementationStep : Step`, inherits from the abstract `Step` base class, and defines no additional properties beyond those inherited from `Step`.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Models/ValidationStep.cs` and confirm that the class is declared as `public class ValidationStep : Step`, inherits from the abstract `Step` base class, and defines no additional properties beyond those inherited from `Step`.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors — both derived classes should compile cleanly since they only depend on the `Step` base class which uses primitive types exclusively.

## Depends On
PH3-T02 (Create Step Entity — the abstract `Step` base class must exist before creating derived subclasses)

## References
- [System Design Specification - Section 4.2: Step Entity](system_design_specification.md#42-step-entity) - Property definitions and constraints for the Step entity; notes that ImplementationSteps and ValidationSteps are differentiated types stored in a single Steps table.
- [System Design Specification - Section 8.2: Schema Design](system_design_specification.md#82-schema-design) - EF Core configuration note about `StepType` discriminator column for TPH mapping; null/empty step handling requiring empty arrays.
- [Implementation Plan - Design Decision #4](implementation_plan.md) - TPH Inheritance for Steps: ImplementationSteps and ValidationSteps share the same `Steps` table with a `StepType` discriminator column configured in EF Core.
- Consideration: These derived classes are intentionally minimal — they do not add any properties beyond what is inherited from `Step`. Their existence solely enables EF Core to set the correct `StepType` discriminator value automatically based on runtime type, eliminating manual type-checking logic in the service layer.
- Evaluation: Using TPH inheritance with dedicated derived types (rather than a single Step class with a string enum field) provides compile-time type safety when creating steps and ensures the discriminator is managed by EF Core rather than application code, reducing the risk of inconsistent step-type values.

## Technology
C#, .NET 10, Entity Framework Core, Domain Models, TPH Inheritance, Clean Architecture
