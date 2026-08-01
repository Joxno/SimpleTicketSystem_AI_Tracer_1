# Create TicketMcpTool Class with [McpServerToolType]

## Ticket ID
PH8-T04

## Ticket Title
Create the `TicketMcpTool` Class Marked with `[McpServerToolType]` Containing All Six MCP Tool Methods

## Description & Scope

Create the `TicketMcpTool` class in the `SimpleTicketSystem.Api/Mcp/` directory that serves as the primary MCP tool provider for the ticket management system. This class is decorated with `[McpServerToolType]` to signal to the MCP framework that it contains methods exposed as callable tools for AI agents.

The class must define six tool methods corresponding to the full ticket CRUD lifecycle plus status change and search operations, each decorated with `[McpServerTool]`. Every method delegates to `ITicketService` — no business logic is duplicated in this layer. The MCP tool class acts purely as a protocol adapter: it receives structured parameters from the MCP SDK, calls the service layer, and returns results in a format compatible with the MCP protocol.

**In Scope:**
- Create `TicketMcpTool.cs` in `SimpleTicketSystem.Api/Mcp/` directory
- Mark the class with `[McpServerToolType]` attribute
- Define six tool methods: `ReadTicket`, `CreateTicket`, `UpdateTicket`, `DeleteTicket`, `ChangeStatus`, and `SearchForTicket`
- Decorate each method with `[McpServerTool]` and `[Description]` attributes for AI agent discoverability
- Inject `ITicketService` via constructor DI
- Map MCP tool parameters to existing DTOs (`CreateTicketRequestDto`, `UpdateTicketRequestDto`) before calling the service layer
- Return results as structured objects compatible with MCP protocol (using existing DTOs like `TicketDetailDto` and `SummaryTicketDto`)
- Add XML documentation comments to all public members

**Out of Scope:**
- Implementing JSON Schema definitions for tool parameters (PH8-T11)
- Registering the MCP server in Program.cs with `MapMcpServer()` (PH8-T12)
- Mapping MCP errors to ProblemDetails format (PH8-T13)
- Business logic implementation — that lives in the service layer (Phase 6 tickets)

## Implementation Steps

### Phase 1: Create TicketMcpTool Class Skeleton

- Step 1. Create the file `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` with the class skeleton, required using directives, and `[McpServerToolType]` attribute:

```csharp
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace SimpleTicketSystem.Api.Mcp;

/// <summary>
/// MCP tool provider for ticket management operations.
/// Exposes tools for reading, creating, updating, deleting, and searching tickets.
/// </summary>
[McpServerToolType]
public class TicketMcpTool
{
}
```

The `[McpServerToolType]` attribute marks this class as an MCP tool provider. The MCP SDK will scan the assembly at startup (via `WithToolsFromAssembly()`) and discover all methods decorated with `[McpServerTool]`. The class resides in the `SimpleTicketSystem.Api.Mcp` namespace alongside the abstraction layer defined in PH8-T02 and PH8-T03.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Add the constructor with DI injection for `ITicketService`. This service is the primary dependency — all tool methods delegate to it rather than duplicating business logic:

```csharp
private readonly ITicketService _ticketService;

/// <summary>
/// Initializes a new instance of the <see cref="TicketMcpTool"/> class.
/// </summary>
/// <param name="ticketService">The ticket service for all ticket operations.</param>
public TicketMcpTool(ITicketService ticketService)
{
    _ticketService = ticketService;
}
```

Using `ITicketService` (registered as scoped in PH6-T13) ensures the tool class is decoupled from data access details. The MCP framework will instantiate this class and manage its lifetime, injecting the service layer dependency automatically through DI.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Implement ReadTicket Tool Method

- Step 3. Add the `ReadTicket` method that retrieves full ticket details by ID. This is the primary read operation for AI agents needing complete ticket information including steps and audit timestamps:

```csharp
/// <summary>
/// Reads full details of a specific ticket by ID, including all steps and audit timestamps.
/// </summary>
/// <param name="ticketId">The ID of the ticket to read.</param>
[McpServerTool]
[Description("Read full details of a specific ticket by ID")]
public async Task<object?> ReadTicket(
    [Description("The ID of the ticket to read")] int ticketId)
{
    var ticket = await _ticketService.GetByIdAsync(ticketId);
    
    if (ticket == null)
    {
        return new { error = true, message = $"Ticket with ID {ticketId} not found" };
    }

    return MapToTicketDetailDto(ticket);
}
```

This method calls `ITicketService.GetByIdAsync()` and returns the full ticket data. When a ticket is not found, it returns a structured error object (not an exception) because MCP tools should return descriptive errors rather than throwing — this maps cleanly to ProblemDetails format in PH8-T13. The `MapToTicketDetailDto` helper converts domain models to DTOs for clean protocol boundaries.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Implement CreateTicket Tool Method

- Step 4. Add the `CreateTicket` method that creates a new ticket from structured parameters. This method maps MCP tool parameters to `CreateTicketRequestDto` before delegating to the service layer:

```csharp
/// <summary>
/// Creates a new ticket with specified details including steps and dependencies.
/// </summary>
[McpServerTool]
[Description("Create a new ticket with specified details")]
public async Task<object?> CreateTicket(
    [Description("Short title/name of the ticket (required)")] string name,
    [Description("Detailed description of the ticket (optional)")] string? description = null,
    [Description("Initial status (optional, defaults to configured default)")] string? status = null,
    [Description("Implementation steps as JSON array of {content, requiredSkills} (optional)")] 
        object? implementationSteps = null,
    [Description("Validation steps as JSON array of {content, requiredSkills} (optional)")] 
        object? validationSteps = null,
    [Description("Array of ticket IDs this ticket depends on (optional)")] 
        List<int>? dependsOnIds = null)
{
    var requestDto = new CreateTicketRequestDto
    {
        Name = name,
        Description = description,
        Status = status,
        DependsOnIds = dependsOnIds
    };

    // TODO: Map step arrays from MCP parameters to StepInputDto collections (PH8-T06)
    
    var ticket = await _ticketService.CreateAsync(requestDto);
    return MapToTicketDetailDto(ticket);
}
```

The method signature accepts primitive types and `object?` for complex step structures, which will be refined in PH8-T06 to properly deserialize JSON arrays into `StepInputDto` collections. The `[Description]` attributes on parameters help AI agents understand what each parameter expects, improving tool call accuracy.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Implement UpdateTicket Tool Method

- Step 5. Add the `UpdateTicket` method that performs partial updates on an existing ticket. This mirrors the API's PUT endpoint semantics where only provided fields are modified:

```csharp
/// <summary>
/// Updates an existing ticket's properties with partial update semantics.
/// </summary>
[McpServerTool]
[Description("Update an existing ticket's properties (partial update)")]
public async Task<object?> UpdateTicket(
    [Description("The ID of the ticket to update")] int ticketId,
    [Description("New name for the ticket (optional)")] string? name = null,
    [Description("New description (optional)")] string? description = null,
    [Description("New status (optional)")] string? status = null,
    [Description("Implementation steps to replace (optional)")] object? implementationSteps = null,
    [Description("Validation steps to replace (optional)")] object? validationSteps = null,
    [Description("Dependencies to set (optional, replaces existing)")] List<int>? dependsOnIds = null)
{
    var requestDto = new UpdateTicketRequestDto
    {
        Name = name,
        Description = description,
        Status = status,
        DependsOnIds = dependsOnIds
    };

    // TODO: Map step arrays from MCP parameters (PH8-T07)
    
    var ticket = await _ticketService.UpdateAsync(ticketId, requestDto);
    
    if (ticket == null)
    {
        return new { error = true, message = $"Ticket with ID {ticketId} not found" };
    }

    return MapToTicketDetailDto(ticket);
}
```

Partial update semantics mean that omitted fields retain their existing values. The `UpdateTicketRequestDto` uses nullable properties to support this pattern — null values indicate "do not change". Step mapping will be completed in PH8-T07.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Implement DeleteTicket Tool Method

- Step 6. Add the `DeleteTicket` method that deletes a ticket by ID and returns a boolean success indicator or error message:

```csharp
/// <summary>
/// Deletes a ticket by ID. Fails if other tickets depend on this one.
/// </summary>
[McpServerTool]
[Description("Delete a ticket by ID")]
public async Task<object?> DeleteTicket(
    [Description("The ID of the ticket to delete")] int ticketId)
{
    var result = await _ticketService.DeleteAsync(ticketId);
    
    if (!result.Success)
    {
        return new { error = true, message = result.ErrorMessage };
    }

    return new { success = true, message = $"Ticket {ticketId} deleted successfully" };
}
```

The service layer (PH6-T08) handles the dependent ticket check — if other tickets depend on this one, deletion is rejected. The tool returns a structured result object with `success` and `message` fields for clear AI agent parsing. Error messages from the service are propagated through to the MCP response.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 6: Implement ChangeStatus Tool Method

- Step 7. Add the `ChangeStatus` method that changes a ticket's status with config-driven validation. This delegates directly to the service layer — no business rules are duplicated here:

```csharp
/// <summary>
/// Changes the status of an existing ticket. Returns descriptive errors for invalid transitions.
/// </summary>
[McpServerTool]
[Description("Change the status of an existing ticket")]
public async Task<object?> ChangeStatus(
    [Description("The ID of the ticket to update")] int ticketId,
    [Description("New status value (must be a valid configured status)")] string newStatus)
{
    var result = await _ticketService.ChangeStatusAsync(ticketId, newStatus);

    if (result == null)
    {
        return new { error = true, message = $"Ticket with ID {ticketId} not found" };
    }

    return MapToTicketDetailDto(result);
}
```

The service layer validates the status transition against configuration-defined rules (e.g., Completed → Draft is rejected). Invalid transitions cause the service to throw or return null — both cases are handled and converted to structured error responses. This ensures AI agents receive clear, parseable failure reasons.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 7: Implement SearchForTicket Tool Method

- Step 8. Add the `SearchForTicket` method that searches tickets by keyword and returns summary data only (no step details) to optimize payload size:

```csharp
/// <summary>
/// Searches for tickets by keyword in name or description fields. Returns summary data only.
/// </summary>
[McpServerTool]
[Description("Search for tickets by keyword")]
public async Task<object?> SearchForTicket(
    [Description("Search term to match against name and description")] string query)
{
    var results = await _ticketService.SearchAsync(query);
    
    var summaries = results.Select(MapToSummaryTicketDto).ToList();
    return new { tickets = summaries };
}
```

This method returns `SummaryTicketDto` objects (not full ticket details) to minimize payload size for AI agents. Full details are available via the `ReadTicket` tool when needed. The search is case-insensitive substring matching across Name and Description fields, as defined in the service layer (PH6-T11).

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 8: Add DTO Mapping Helper Methods

- Step 9. Add private helper methods to map domain models to DTOs. These ensure clean protocol boundaries between the MCP tool layer and the service/data layer:

```csharp
private static TicketDetailDto MapToTicketDetailDto(Ticket ticket)
{
    return new TicketDetailDto
    {
        Id = ticket.Id,
        Status = ticket.Status,
        Name = ticket.Name,
        Description = ticket.Description,
        ImplementationSteps = ticket.ImplementationSteps.Select(s => new StepDetailDto
        {
            Id = s.Id,
            Content = s.Content,
            RequiredSkills = s.RequiredSkills
        }).ToList(),
        ValidationSteps = ticket.ValidationSteps.Select(s => new StepDetailDto
        {
            Id = s.Id,
            Content = s.Content,
            RequiredSkills = s.RequiredSkills
        }).ToList(),
        DependsOnIds = ticket.Dependencies?.Select(d => d.TargetTicketId).ToList() ?? new List<int>(),
        CreatedAt = ticket.CreatedAt,
        UpdatedAt = ticket.UpdatedAt
    };
}

private static SummaryTicketDto MapToSummaryTicketDto(Ticket ticket)
{
    return new SummaryTicketDto
    {
        Id = ticket.Id,
        Status = ticket.Status,
        Name = ticket.Name,
        Description = ticket.Description?.Length > 200 
            ? ticket.Description[..200] 
            : ticket.Description,
        DependsOnIds = ticket.Dependencies?.Select(d => d.TargetTicketId).ToList() ?? new List<int>()
    };
}
```

These mapping methods convert `Ticket` domain entities to their corresponding DTOs. The description in `SummaryTicketDto` is truncated to 200 characters as specified in the system design. Using LINQ projection keeps the mapping concise and type-safe. These helpers are static since they perform pure data transformation with no side effects or DI dependencies.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 9: Verify Build Succeeds with TicketMcpTool Class

- Step 10. Build the Api project to confirm that the new tool class compiles without errors:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

The build must succeed with zero compilation errors. The `TicketMcpTool` class depends on types from the MCP SDK (`[McpServerToolType]`, `[McpServerTool]`) added in PH8-T01, and on domain models and DTOs already defined in earlier phases. Verify that all six tool methods are present and properly decorated.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Confirm that `SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs` exists and contains the class marked with `[McpServerToolType]`.
- Verification Step 2. Verify all six tool methods are present: `ReadTicket`, `CreateTicket`, `UpdateTicket`, `DeleteTicket`, `ChangeStatus`, and `SearchForTicket`. Each must be decorated with both `[McpServerTool]` and `[Description]` attributes.
- Verification Step 3. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors and zero warnings.
- Verification Step 4. Inspect the class to verify that all tool methods delegate to `ITicketService` — no business logic (validation, dependency checking, circular detection) should be duplicated in this layer.
- Verification Step 5. Verify that parameter `[Description]` attributes are present on every method parameter for AI agent discoverability.

## Depends On
PH8-T03 (Implement McpAbstraction Class — provides the abstraction layer; PH8-T04 uses MCP SDK types like `[McpServerToolType]` and `[McpServerTool]`)

## References
- [Integrate an App Service app as an MCP Server for GitHub Copilot Chat (.NET)](https://learn.microsoft.com/azure/app-service/tutorial-ai-model-context-protocol-server-dotnet) - Official Microsoft tutorial showing `[McpServerToolType]` and `[McpServerTool]` usage patterns with example tool class structure
- [Tutorial: Deploy a .NET MCP server to Azure Container Apps](https://learn.microsoft.com/azure/container-apps/tutorial-mcp-server-dotnet) - Demonstrates the complete flow from `AddMcpServer().WithHttpTransport().WithToolsFromAssembly()` to tool method definitions
- Consideration: The tool class delegates all business logic to `ITicketService`. This prevents duplication of validation rules, dependency checking, and circular detection between the REST API layer (Phase 7) and MCP tools. Both layers share the same service implementation.
- Consideration: Step parameters in `CreateTicket` and `UpdateTicket` are typed as `object?` with TODO comments for PH8-T06/PH8-T07 to implement proper JSON deserialization into `StepInputDto` collections. The MCP SDK may provide automatic parameter binding, but explicit mapping ensures type safety and validation consistency with the REST API layer.
- Evaluation: Six tool methods cover the complete ticket lifecycle matching the six tools defined in SDS section 7. Each method name follows camelCase convention consistent with the MCP protocol naming (e.g., `read_ticket` maps to `ReadTicket`). The `[Description]` attributes provide human-readable descriptions that help AI agents understand each tool's purpose and parameters without relying on natural language inference alone.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, ModelContextProtocol.AspNetCore, MCP Server Tools, ITicketService Integration
