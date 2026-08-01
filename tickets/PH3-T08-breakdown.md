# Create UpdateTicketRequestDto

## Ticket ID
PH3-T08

## Ticket Title
Create UpdateTicketRequestDto for PUT /api/tickets/{id} Partial Update Request Body in Api Project

## Description & Scope

Define the `UpdateTicketRequestDto` request data transfer object used as the input body for the `PUT /api/tickets/{id}` endpoint. This DTO supports partial updates where all fields are nullable/optional — only explicitly provided fields are modified, and omitted fields retain their existing values. The DTO mirrors the shape of CreateTicketRequestDto but with every field made optional (no `[Required]` constraints), following the partial-update semantics documented in SDS Section 11.4.

**In Scope:**
- Create `Dtos/UpdateTicketRequestDto.cs` in the `SimpleTicketSystem.Api` project with all properties matching the PUT request body shape from SDS Section 6.1
- Ensure all fields are nullable — no `[Required]` or mandatory validation attributes on any property
- Reuse the existing `StepInputDto` type (created by PH3-T07) for step arrays in implementation and validation steps
- No required field constraints — this DTO must accept an empty JSON body `{}` to represent "no changes"

**Out of Scope:**
- TicketDetailDto creation (covered by PH3-T06)
- CreateTicketRequestDto creation (covered by PH3-T07)
- StepRequestDto creation (covered by PH3-T09 — note: StepInputDto from PH3-T07 is reused here; StepRequestDto may be the same or similar but is a separate ticket)
- Service layer partial update logic (covered by Phase 6 tickets, specifically PH6-T06)
- API endpoint implementation that accepts this DTO (covered by Phase 7 tickets, specifically PH7-T06)

## Implementation Steps

### Phase 1: UpdateTicketRequestDto File Creation and Basic Structure

- Step 1. Create a new file `SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Dtos;` at the top of the file.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Optional Core Properties (All Nullable)

- Step 2. In `SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs`, define the name property `public string? Name { get; set; }`. This is nullable — unlike CreateTicketRequestDto where Name is required, here it is optional because partial updates may not include a new name. No `[Required]` attribute per SDS Section 11.4 partial update semantics.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 3. In `SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs`, define the description property `public string? Description { get; set; }`. This is nullable — when omitted from the request body, the existing description is preserved by the service layer (PH6-T06).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. In `SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs`, define the status property `public string? Status { get; set; }`. This is nullable — when omitted from the request body, the existing status is preserved by the service layer. When provided, the service layer will validate that the transition is allowed per the configured status workflow (PH6-T07).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Step Collection Properties

- Step 5. In `SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs`, define the implementation steps property `public List<StepInputDto>? ImplementationSteps { get; set; }`. This is nullable — when omitted, existing implementation steps are preserved. When provided (even as an empty list), the service layer will replace the current implementation steps with the new collection per SDS Section 6.1 update behavior.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 6. In `SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs`, define the validation steps property `public List<StepInputDto>? ValidationSteps { get; set; }`. This is nullable — when omitted, existing validation steps are preserved. When provided (even as an empty list), the service layer will replace the current validation steps with the new collection per SDS Section 6.1 update behavior.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Dependency IDs Property

- Step 7. In `SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs`, define the dependency IDs property `public List<int>? DependsOnIds { get; set; }`. This is nullable — when omitted, existing dependencies are preserved. When provided (even as an empty list), the service layer will replace the current dependencies with the new collection and validate for circular dependencies (PH6-T07).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Build Verification

- Step 8. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. UpdateTicketRequestDto references StepInputDto which was created in PH3-T07, so that ticket must be completed first for this to compile cleanly.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Dtos/UpdateTicketRequestDto.cs` and confirm that all six properties are present with correct nullable types: `Name` (string?, nullable), `Description` (string?, nullable), `Status` (string?, nullable), `ImplementationSteps` (List<StepInputDto>?, nullable), `ValidationSteps` (List<StepInputDto>?, nullable), and `DependsOnIds` (List<int>?, nullable).
- Verification Step 2. Confirm that NO property in UpdateTicketRequestDto has a `[Required]` attribute — all fields must be optional per SDS Section 11.4 partial update semantics. This ensures the API accepts minimal or empty update requests.
- Verification Step 3. Compare `UpdateTicketRequestDto.cs` with `CreateTicketRequestDto.cs` and verify that the structural difference is: CreateTicketRequestDto has `[Required]` on Name (non-null string), while UpdateTicketRequestDto has all fields as nullable (string?). All other property names, types, and step array structures should be identical.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.

## Depends On
PH3-T07 (Create CreateTicketRequestDto — establishes the Dtos directory structure and creates StepInputDto which is reused by UpdateTicketRequestDto for step arrays)

## References
- [System Design Specification - Section 6.1: REST API Endpoints](system_design_specification.md#61-rest-api-endpoints) - PUT /api/tickets/{id} request body format showing all fields are optional (nullable), partial update semantics where omitted fields retain existing values, and step array structure with content/requiredSkills.
- [System Design Specification - Section 11.4: API Semantics Note](system_design_specification.md#114-api-semantics-note) - Documents that the PUT endpoint accepts partial updates rather than requiring full resource replacement. Fields omitted from the request body retain their existing values and are NOT nullified.
- [System Design Specification - Section 4.1: Ticket Entity](system_design_specification.md#41-ticket-entity) - Source of truth for ticket properties that inform UpdateTicketRequestDto field names and types.
- Consideration: Step arrays (ImplementationSteps, ValidationSteps) use `List<StepInputDto>?` rather than `List<StepInputDto>[]`. When provided as an empty list, this signals "remove all steps" — the service layer must distinguish between null (preserve existing) and empty list (clear all). This distinction is handled in PH6-T06.
- Evaluation: Reusing StepInputDto from CreateTicketRequestDto rather than creating a separate step type for updates keeps the codebase lean and consistent. Both create and update operations accept the same step input shape, differing only in whether fields are required or optional at the parent DTO level.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, DTOs, Data Annotations, Clean Architecture
