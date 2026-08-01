# Create CreateTicketRequestDto

## Ticket ID
PH3-T07

## Ticket Title
Create CreateTicketRequestDto for POST /api/tickets Request Body in Api Project

## Description & Scope

Define the `CreateTicketRequestDto` request data transfer object used as the input body for the `POST /api/tickets` endpoint. This DTO captures all fields required to create a new ticket: Name (required), Description (optional), Status (optional, defaults to configured default), ImplementationSteps (optional array), ValidationSteps (optional array), and DependsOnIds (optional array of integers).

This DTO enforces validation at the model level using data annotations (`[Required]`, `[MaxLength]`) so that ASP.NET Core model state validation automatically rejects invalid requests before they reach the service layer.

**In Scope:**
- Create `Dtos/CreateTicketRequestDto.cs` in the `SimpleTicketSystem.Api` project with all properties matching the POST request body shape from SDS Section 6.1
- Add `[Required]` and `[MaxLength]` data annotations on the Name property to enforce server-side validation constraints (max 200 characters per SDS Section 4.1)
- Define step input arrays using a lightweight `StepInputDto` type that captures Content (required, non-empty) and RequiredSkills (optional), matching the shape from SDS Section 6.1 request format
- Ensure all optional fields are nullable or have sensible defaults

**Out of Scope:**
- TicketDetailDto creation (covered by PH3-T06)
- UpdateTicketRequestDto creation (covered by PH3-T08)
- StepRequestDto creation (covered by PH3-T09 — note: StepRequestDto may be the same as or similar to StepInputDto; this ticket focuses on CreateTicketRequestDto structure)
- Service layer validation logic beyond data annotations (covered by Phase 6 tickets)
- API endpoint implementation that accepts this DTO (covered by Phase 7 tickets, specifically PH7-T05)

## Implementation Steps

### Phase 1: Step Input DTO Creation

- Step 1. Create a new file `SimpleTicketSystem.Api/Dtos/StepInputDto.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Dtos;` at the top of the file. This lightweight DTO represents an individual step input within the create ticket request body, matching the JSON shape from SDS Section 6.1: `{ "content": "string", "requiredSkills": "string?" }`.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. In `SimpleTicketSystem.Api/Dtos/StepInputDto.cs`, define the content property `public string Content { get; set; } = string.Empty;` with a `[Required]` data annotation from `System.ComponentModel.DataAnnotations`. This is a required field per SDS Section 4.2 constraints — step content must be non-null and non-empty. Default to empty string for safe initialization.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 3. In `SimpleTicketSystem.Api/Dtos/StepInputDto.cs`, define the required skills property `public string? RequiredSkills { get; set; }`. This is optional (nullable) per SDS Section 4.2 — a comma-separated list of AI skills relevant to the step action.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: CreateTicketRequestDto File Creation and Basic Structure

- Step 4. Create a new file `SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Dtos;` at the top of the file.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Core Required Properties with Validation

- Step 5. In `SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs`, define the name property `public string Name { get; set; } = string.Empty;` with `[Required]` and `[MaxLength(200)]` data annotations from `System.ComponentModel.DataAnnotations`. This is the only required field in the create request per SDS Section 6.1 — Name must be present and cannot exceed 200 characters as specified in SDS Section 4.1 constraints.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Optional Core Properties

- Step 6. In `SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs`, define the description property `public string? Description { get; set; }`. This is nullable because ticket descriptions are optional per SDS Section 4.1. No `[Required]` attribute — absence means null/empty description.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 7. In `SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs`, define the status property `public string? Status { get; set; }`. This is nullable because when omitted from the request, the service layer will default to the configured default status (e.g., "Draft") from appsettings.json as specified in SDS Section 11.1. The DTO does not enforce a default value — that logic belongs in the service layer (PH6-T03).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Step Collection Properties

- Step 8. In `SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs`, define the implementation steps property `public List<StepInputDto>? ImplementationSteps { get; set; }`. This is nullable because a ticket can be created without any implementation steps. When provided, each element must have non-null Content (enforced by StepInputDto validation).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 9. In `SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs`, define the validation steps property `public List<StepInputDto>? ValidationSteps { get; set; }`. This is nullable because a ticket can be created without any validation steps. When provided, each element must have non-null Content (enforced by StepInputDto validation).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Dependency IDs Property

- Step 10. In `SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs`, define the dependency IDs property `public List<int>? DependsOnIds { get; set; }`. This is nullable because a ticket can be created without dependencies. When provided, this array contains target ticket IDs that this new ticket depends on (blockers). The service layer will validate that referenced IDs exist and detect circular dependencies (PH6-T04, PH6-T05).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 7: Build Verification

- Step 11. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. Both CreateTicketRequestDto and StepInputDto are standalone DTOs with no references to domain entities, so they should compile cleanly without depending on model classes being present.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Dtos/CreateTicketRequestDto.cs` and confirm that all six properties are present with correct types and nullability: `Name` (string, non-null, with `[Required]` and `[MaxLength(200)]`), `Description` (string?, nullable), `Status` (string?, nullable), `ImplementationSteps` (List<StepInputDto>?, nullable), `ValidationSteps` (List<StepInputDto>?, nullable), and `DependsOnIds` (List<int>?, nullable).
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Dtos/StepInputDto.cs` and confirm that both properties are present with correct types: `Content` (string, non-null, with `[Required]`) and `RequiredSkills` (string?, nullable).
- Verification Step 3. Confirm that only the `Name` property has a `[Required]` attribute — all other fields in CreateTicketRequestDto must be optional/nullable per SDS Section 6.1 POST request format. This ensures the API accepts minimal create requests containing only a Name.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.

## Depends On
PH3-T06 (Create TicketDetailDto — establishes the Dtos directory structure, naming conventions, and StepInputDto patterns in the Api project)

## References
- [System Design Specification - Section 6.1: REST API Endpoints](system_design_specification.md#61-rest-api-endpoints) - POST /api/tickets request body format showing all fields (name required, rest optional), step array structure with content/requiredSkills, and dependsOnIds integer array.
- [System Design Specification - Section 4.1: Ticket Entity](system_design_specification.md#41-ticket-entity) - Source of truth for Name max length (200 chars) and Description constraints that inform data annotation choices.
- [System Design Specification - Section 4.2: Step Entity](system_design_specification.md#42-step-entity) - Defines step properties (Content required, RequiredSkills optional) that inform the StepInputDto structure used within CreateTicketRequestDto.
- Consideration: The `Status` field is nullable in this DTO rather than having a default value like `"Draft"`. Defaulting status belongs in the service layer (PH6-T03), not at the DTO level, because the default status is config-driven from appsettings.json and should not be hardcoded into the model.
- Evaluation: Using `StepInputDto` for step arrays within CreateTicketRequestDto (rather than reusing StepDetailDto or domain entities) keeps request input types separate from response output types, following Clean Architecture principles. This allows independent evolution of input validation rules vs output formatting.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, DTOs, Data Annotations, Clean Architecture
