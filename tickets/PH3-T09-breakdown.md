# Create StepRequestDto

## Ticket ID
PH3-T09

## Ticket Title
Create StepRequestDto for Lightweight Step Input in Api Project

## Description & Scope

Define the `StepRequestDto` data transfer object that represents a single step input with two properties: Content (required, non-empty) and RequiredSkills (optional). This DTO serves as a standalone, reusable step definition type that can be used across multiple request scenarios beyond just ticket creation — for example when adding steps to an existing ticket or managing steps independently.

While `StepInputDto` was created alongside `CreateTicketRequestDto` in PH3-T07 and is embedded within that DTO's structure, `StepRequestDto` provides a dedicated, top-level step input type with explicit non-empty content validation. This separation allows independent evolution of step input rules without coupling to the create-ticket request shape.

**In Scope:**
- Create `Dtos/StepRequestDto.cs` in the `SimpleTicketSystem.Api` project with Content (required, non-empty) and RequiredSkills (optional) properties
- Add `[Required]` data annotation on Content to enforce non-null validation
- Add `[MaxLength(1000)]` data annotation on Content per SDS Section 4.2 constraint (max 1000 chars for step content)
- Ensure the DTO is self-contained and compiles independently without referencing domain entities

**Out of Scope:**
- StepInputDto creation (already covered by PH3-T07 — StepRequestDto is a separate, parallel type)
- TicketDetailDto creation (covered by PH3-T06)
- CreateTicketRequestDto creation (covered by PH3-T07)
- UpdateTicketRequestDto creation (covered by PH3-T08)
- Service layer validation logic beyond data annotations (covered by Phase 6 tickets)
- API endpoint implementation that accepts this DTO (covered by Phase 7 tickets)

## Implementation Steps

### Phase 1: StepRequestDto File Creation and Basic Structure

- Step 1. Create a new file `SimpleTicketSystem.Api/Dtos/StepRequestDto.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Dtos;` at the top of the file.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Content Property with Required and Non-Empty Validation

- Step 2. In `SimpleTicketSystem.Api/Dtos/StepRequestDto.cs`, define the content property `public string Content { get; set; } = string.Empty;` with `[Required]` data annotation from `System.ComponentModel.DataAnnotations`. This is a required field per SDS Section 4.2 constraints — step content must be non-null and non-empty. Default to empty string for safe initialization.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 3. In `SimpleTicketSystem.Api/Dtos/StepRequestDto.cs`, add the `[MaxLength(1000)]` data annotation on the Content property from `System.ComponentModel.DataAnnotations`. Per SDS Section 4.2, step content cannot exceed 1000 characters. This enforces server-side validation that rejects overly long step descriptions before reaching the service layer.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: RequiredSkills Optional Property

- Step 4. In `SimpleTicketSystem.Api/Dtos/StepRequestDto.cs`, define the required skills property `public string? RequiredSkills { get; set; }`. This is optional (nullable) per SDS Section 4.2 — a comma-separated list of AI skills relevant to the step action. No `[Required]` attribute since this field may be omitted from requests.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Build Verification

- Step 5. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. StepRequestDto is a standalone DTO with no references to domain entities or other DTOs, so it should compile cleanly without depending on any other ticket being completed first (though PH3-T08 must be done per the implementation plan dependency order).
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Dtos/StepRequestDto.cs` and confirm that both properties are present with correct types, nullability, and validation attributes: `Content` (string, non-null, with `[Required]` and `[MaxLength(1000)]`) and `RequiredSkills` (string?, nullable).
- Verification Step 2. Confirm that the Content property has both `[Required]` and `[MaxLength(1000)]` annotations — this ensures ASP.NET Core model state validation rejects null, empty, or overly long step content automatically before the request reaches the service layer.
- Verification Step 3. Compare `StepRequestDto.cs` with `StepInputDto.cs` (from PH3-T07) and verify that both define similar properties (Content + RequiredSkills), but StepRequestDto includes `[MaxLength(1000)]` on Content while StepInputDto may not — confirming they are distinct types with potentially different validation rules.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.

## Depends On
PH3-T08 (Create UpdateTicketRequestDto — establishes the Dtos directory structure and naming conventions in the Api project; this is the final Phase 3 DTO ticket)

## References
- [System Design Specification - Section 4.2: Step Entity](system_design_specification.md#42-step-entity) - Source of truth for step properties (Content required, max 1000 chars; RequiredSkills optional, max 500 chars) that inform StepRequestDto structure and validation attributes.
- [System Design Specification - Section 6.1: REST API Endpoints](system_design_specification.md#61-rest-api-endpoints) - POST /api/tickets request body format showing step array structure with content/requiredSkills fields used in create and update operations.
- Consideration: StepRequestDto is structurally similar to StepInputDto (from PH3-T07), but serves as a dedicated, top-level step input type rather than one embedded within CreateTicketRequestDto. This separation allows independent validation rules — for example, StepRequestDto enforces `[MaxLength(1000)]` on Content while StepInputDto may have different constraints. Both types can coexist and evolve independently.
- Evaluation: Creating a separate StepRequestDto alongside the existing StepInputDto provides flexibility for future use cases where steps are created or updated outside of ticket creation (e.g., adding steps to an existing ticket via a dedicated endpoint). Keeping step input as its own DTO type rather than embedding it only within CreateTicketRequestDto follows Clean Architecture principles of separating concerns.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, DTOs, Data Annotations, Clean Architecture
