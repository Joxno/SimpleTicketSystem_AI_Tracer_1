# Create SummaryTicketDto

## Ticket ID
PH3-T05

## Ticket Title
Create SummaryTicketDto for List and Search Results in Api Project

## Description & Scope

Define the `SummaryTicketDto` lightweight data transfer object used for list and search API responses. This DTO returns only essential ticket fields (Id, Status, Name, truncated Description, DependsOnIds) without step details, optimizing payload size for overview pages and MCP search results as specified in SDS Section 6.1 and Section 7.

**In Scope:**
- Create `Dtos/SummaryTicketDto.cs` in the `SimpleTicketSystem.Api` project with properties matching the list/search response shape from SDS Section 6.1
- Define proper types, nullability annotations, and naming conventions (camelCase JSON serialization) for each property
- Ensure the DTO excludes step details (`ImplementationSteps`, `ValidationSteps`) to keep payloads minimal

**Out of Scope:**
- TicketDetailDto creation (covered by PH3-T06)
- CreateTicketRequestDto / UpdateTicketRequestDto creation (covered by PH3-T07, PH3-T08)
- StepRequestDto creation (covered by PH3-T09)
- Service layer projection logic from entity to DTO (covered by Phase 6 tickets)
- API endpoint implementation that returns this DTO (covered by Phase 7 tickets)

## Implementation Steps

### Phase 1: File Creation and Basic Structure

- Step 1. Ensure the directory `SimpleTicketSystem.Api/Dtos` exists. If it does not exist, create it to hold data transfer objects following Clean Architecture conventions (separate from domain entities in `Models/`).
- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

- Step 2. Create a new file `SimpleTicketSystem.Api/Dtos/SummaryTicketDto.cs`. Add the namespace declaration `namespace SimpleTicketSystem.Api.Dtos;` at the top of the file.
- Relevant Skills: csharp-code-style

### Phase 2: DTO Property Definitions

- Step 3. In `SimpleTicketSystem.Api/Dtos/SummaryTicketDto.cs`, define the ticket identifier property `public int Id { get; set; }`. This maps to the auto-generated primary key from the Tickets table and is non-nullable since every persisted ticket has an ID.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 4. In `SimpleTicketSystem.Api/Dtos/SummaryTicketDto.cs`, define the status property `public string Status { get; set; } = string.Empty;`. Use `string` type (not enum) to match config-driven status values from SDS Section 11.1. Default to empty string for safe initialization.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 5. In `SimpleTicketSystem.Api/Dtos/SummaryTicketDto.cs`, define the name property `public string Name { get; set; } = string.Empty;`. This is a required field on the entity side (non-null), so this DTO property is non-nullable with an empty string default for safe initialization.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 6. In `SimpleTicketSystem.Api/Dtos/SummaryTicketDto.cs`, define the description property `public string? Description { get; set; }`. This is nullable because: (a) the underlying entity allows null descriptions, and (b) this DTO should truncate long descriptions to ~200 characters as specified in SDS Section 6.1 list response format. The truncation logic will be implemented in the service layer during projection (PH6-T10).
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 7. In `SimpleTicketSystem.Api/Dtos/SummaryTicketDto.cs`, define the dependency IDs property `public List<int> DependsOnIds { get; set; } = new();`. This represents the target ticket IDs this ticket depends on (the blockers). Initialize with an empty list for null safety when a ticket has no dependencies.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Build Verification

- Step 8. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. The SummaryTicketDto is a standalone DTO with no references to domain entities, so it should compile cleanly without depending on other model classes being present.
- Relevant Skills: setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Dtos/SummaryTicketDto.cs` and confirm that all five properties are present with correct types: `Id` (int), `Status` (string, default empty string), `Name` (string, default empty string), `Description` (string?, nullable), and `DependsOnIds` (List<int>, initialized to empty list).
- Verification Step 2. Confirm that the DTO does NOT include step-related properties (`ImplementationSteps`, `ValidationSteps`) or audit timestamps (`CreatedAt`, `UpdatedAt`), as these are intentionally excluded from summary data per SDS Section 6.1 design for payload optimization.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.

## Depends On
PH3-T04 (Create TicketDependency Entity — defines the dependency model that informs how `DependsOnIds` is structured as a list of integers)

## References
- [System Design Specification - Section 6.1: REST API Endpoints](system_design_specification.md#61-rest-api-endpoints) - List endpoint response format showing summary ticket shape with truncated description and dependency IDs, excluding step details.
- [System Design Specification - Section 7: MCP Server Tools](system_design_specification.md#7-mcp-server-tools) - The `search_for_ticket` tool returns SummaryTicket objects matching this DTO shape; confirms that search results exclude step details for payload optimization.
- Consideration: Description truncation (to ~200 characters) is NOT performed at the DTO level. The DTO simply holds a nullable string; the service layer (PH6-T10) performs the truncation during entity-to-DTO projection using `Substring(0, Math.Min(description.Length, 200))` or similar logic.
- Evaluation: Using a dedicated SummaryTicketDto rather than returning full TicketDetailDto for list/search operations significantly reduces payload size by excluding step arrays and audit timestamps. This follows SDS design note #8 about optimizing summary data payloads.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, DTOs, Clean Architecture
