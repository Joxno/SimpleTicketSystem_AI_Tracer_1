# Create TicketDetailDto

## Ticket ID
PH3-T06

## Ticket Title
Create TicketDetailDto for Full Ticket Detail API Responses in Api Project

## Description & Scope

Define the `TicketDetailDto` full data transfer object used for single-ticket detail responses (`GET /api/tickets/{id}`) and MCP `read_ticket` tool results. This DTO returns all ticket properties including step details (ImplementationSteps, ValidationSteps), dependency IDs, and audit timestamps — matching the complete API response shape specified in SDS Section 6.1.

A supporting `StepDetailDto` is also created to represent individual step objects within the detail response, providing structured types for step ID, content, and required skills.

**In Scope:**
- Create `Dtos/TicketDetailDto.cs` in the `SimpleTicketSystem.Api` project with all properties matching SDS Section 6.1 full ticket response shape
- Create `Dtos/StepDetailDto.cs` as a nested step DTO for use within TicketDetailDto
- Define proper types, nullability annotations, and naming conventions (camelCase JSON serialization) for each property
- Ensure the DTO includes step details (`ImplementationSteps`, `ValidationSteps`) and audit timestamps (`CreatedAt`, `UpdatedAt`)

**Out of Scope:**
- SummaryTicketDto creation (covered by PH3-T05)
- CreateTicketRequestDto / UpdateTicketRequestDto creation (covered by PH3-T07, PH3-T08)
- StepRequestDto creation (covered by PH3-T09)
- Service layer projection logic from entity to DTO (covered by Phase 6 tickets)
- API endpoint implementation that returns this DTO (covered by Phase 7 tickets)

## Implementation Steps

### Phase 1: StepDetailDto Creation

- Step 1. Create a new file `SimpleTicketSystem.Api/Dtos/StepDetailDto.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Dtos;` at the top of the file. This DTO represents an individual step (implementation or validation) within a full ticket detail response.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. In `SimpleTicketSystem.Api/Dtos/StepDetailDto.cs`, define the step identifier property `public int Id { get; set; }`. This maps to the auto-generated primary key from the Steps table and is non-nullable since every persisted step has an ID.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 3. In `SimpleTicketSystem.Api/Dtos/StepDetailDto.cs`, define the content property `public string Content { get; set; } = string.Empty;`. This is a required field (non-null) per SDS Section 4.2 constraints. Default to empty string for safe initialization.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. In `SimpleTicketSystem.Api/Dtos/StepDetailDto.cs`, define the required skills property `public string? RequiredSkills { get; set; }`. This is optional (nullable) per SDS Section 4.2 — a comma-separated list of AI skills relevant to the step action.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: TicketDetailDto File Creation and Basic Structure

- Step 5. Create a new file `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Dtos;` at the top of the file.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: TicketDetailDto Core Properties

- Step 6. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the ticket identifier property `public int Id { get; set; }`. This maps to the auto-generated primary key from the Tickets table and is non-nullable since every persisted ticket has an ID.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 7. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the status property `public string Status { get; set; } = string.Empty;`. Use `string` type (not enum) to match config-driven status values from SDS Section 11.1. Default to empty string for safe initialization.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 8. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the name property `public string Name { get; set; } = string.Empty;`. This is a required field on the entity side (non-null), so this DTO property is non-nullable with an empty string default for safe initialization.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 9. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the description property `public string? Description { get; set; }`. This is nullable because the underlying entity allows null descriptions. Unlike SummaryTicketDto which truncates descriptions, this DTO returns the full description text for detail views.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: TicketDetailDto Step Collections

- Step 10. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the implementation steps property `public List<StepDetailDto> ImplementationSteps { get; set; } = new();`. This represents the ordered list of implementation steps for this ticket, typed as `StepDetailDto` objects. Initialize with an empty list for null safety when a ticket has no implementation steps.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 11. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the validation steps property `public List<StepDetailDto> ValidationSteps { get; set; } = new();`. This represents the ordered list of validation/verification steps for this ticket, typed as `StepDetailDto` objects. Initialize with an empty list for null safety when a ticket has no validation steps.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: TicketDetailDto Dependencies and Audit Fields

- Step 12. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the dependency IDs property `public List<int> DependsOnIds { get; set; } = new();`. This represents the target ticket IDs this ticket depends on (the blockers). Initialize with an empty list for null safety when a ticket has no dependencies.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 13. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the creation timestamp property `public DateTimeOffset CreatedAt { get; set; }`. This is non-nullable and represents when the ticket was first created, auto-set by EF Core value generators.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 14. In `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs`, define the modification timestamp property `public DateTimeOffset UpdatedAt { get; set; }`. This is non-nullable and represents when the ticket was last modified, auto-updated by EF Core value generators on every change.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Build Verification

- Step 15. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. Both TicketDetailDto and StepDetailDto are standalone DTOs with no references to domain entities, so they should compile cleanly without depending on model classes being present.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Dtos/TicketDetailDto.cs` and confirm that all nine properties are present with correct types: `Id` (int), `Status` (string, default empty string), `Name` (string, default empty string), `Description` (string?, nullable), `ImplementationSteps` (List<StepDetailDto>, initialized to empty list), `ValidationSteps` (List<StepDetailDto>, initialized to empty list), `DependsOnIds` (List<int>, initialized to empty list), `CreatedAt` (DateTimeOffset), and `UpdatedAt` (DateTimeOffset).
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Dtos/StepDetailDto.cs` and confirm that all three properties are present with correct types: `Id` (int), `Content` (string, default empty string), and `RequiredSkills` (string?, nullable).
- Verification Step 3. Confirm that the TicketDetailDto property structure exactly matches the JSON response shape from SDS Section 6.1 for `GET /api/tickets/{id}` — including step arrays with id/content/requiredSkills, dependency IDs array, and ISO 8601 DateTimeOffset audit timestamps.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.

## Depends On
PH3-T05 (Create SummaryTicketDto — establishes the Dtos directory structure and naming conventions in the Api project)

## References
- [System Design Specification - Section 6.1: REST API Endpoints](system_design_specification.md#61-rest-api-endpoints) - Full ticket detail response format for `GET /api/tickets/{id}` showing complete property shape including steps, dependencies, and audit timestamps.
- [System Design Specification - Section 4.1: Ticket Entity](system_design_specification.md#41-ticket-entity) - Source of truth for all ticket properties, types, and constraints that the DTO must represent.
- [System Design Specification - Section 4.2: Step Entity](system_design_specification.md#42-step-entity) - Defines step properties (Id, Content, RequiredSkills) that inform the StepDetailDto structure.
- [System Design Specification - Section 7: MCP Server Tools](system_design_specification.md#7-mcp-server-tools) - The `read_ticket` tool returns full ticket data matching this DTO shape; confirms that detail responses include step details and audit timestamps.
- Consideration: Unlike SummaryTicketDto which truncates descriptions, TicketDetailDto returns the full description text without truncation. Truncation is only applied in the service layer projection for summary/list results (PH6-T10).
- Evaluation: Creating a separate StepDetailDto (rather than reusing domain `Step` entities directly in DTOs) follows Clean Architecture principles by keeping API response shapes decoupled from internal data models, allowing independent evolution of each.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, DTOs, Clean Architecture
