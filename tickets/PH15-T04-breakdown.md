# End-to-End Test: MCP Tool Integration

## Ticket ID
PH15-T04

## Ticket Title
End-to-End Verification: Call MCP Tools via Streamable HTTP Transport at `/mcp`

## Description & Scope

Perform an end-to-end integration test that exercises all six MCP tools exposed by the `TicketMcpTool` class through the streamable HTTP transport endpoint at `/mcp`. This validates the full MCP data flow from HTTP request → MCP SDK deserialization → tool invocation → service layer delegation → ITicketService operations → SQLite persistence, and verifies that error responses map to ProblemDetails-compatible format.

**In Scope:**
- Start the API application via Aspire AppHost or direct `dotnet run`
- Call each of the six MCP tools (create_ticket, read_ticket, update_ticket, change_status, delete_ticket, search_for_ticket) via HTTP POST requests to `/mcp`
- Verify successful tool execution returns correct data structures matching expected DTO shapes
- Test error handling by triggering known failure conditions (e.g., invalid status transition, non-existent ticket ID) and verify errors map to ProblemDetails-compatible format
- Confirm that MCP-created tickets are visible through the REST API endpoints (cross-layer verification)

**Out of Scope:**
- Testing via a full MCP client framework or AI agent integration — raw HTTP requests suffice for this test
- Frontend UI testing (covered by PH15-T05)
- Unit testing of service layer logic (covered in Phase 6 tickets)

## Implementation Steps

### Phase 1: Prepare Test Environment

- Step 1. Ensure the API project builds cleanly by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the solution root directory. Confirm zero compilation errors and no warnings treated as errors.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Verify that the AppData directory exists at the expected path by running `Test-Path "SimpleTicketSystem.Api/AppData"` from the solution root. If the directory does not exist, create it with `New-Item -ItemType Directory -Force -Path "SimpleTicketSystem.Api/AppData"`.
- Relevant Skills: design-architecture-configuration

### Phase 2: Start the API Application

- Step 3. Start the Aspire AppHost from the solution root by running `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj`. Wait for startup to complete (check console output for "Now listening on:" messages for both Api and Frontend projects).
- Relevant Skills: best-practices-dotnet-web-api

- Step 4. Identify the API base URL from the AppHost console output. Look for the line indicating the Api project's HTTP endpoint (e.g., `http://localhost:5000`). Record this URL as `$ApiBaseUrl` for use in subsequent test requests.
- Relevant Skills: best-practices-dotnet-web-api

### Phase 3: Test CreateTicket MCP Tool

- Step 5. Send an HTTP POST request to the `/mcp` endpoint with a JSON payload invoking the `create_ticket` tool. Use PowerShell's `Invoke-RestMethod`:

```powershell
$ApiBaseUrl = "http://localhost:5000"  # Adjust based on actual port from Step 4

$CreatePayload = @{
    method = "tools/call"
    params = @{
        name = "create_ticket"
        arguments = @{
            Name = "MCP E2E Test Ticket"
            Description = "Ticket created via MCP tool for end-to-end integration testing."
            Status = "Draft"
            ImplementationSteps = @(
                @{ Content = "Implement feature A" },
                @{ Content = "Add tests for feature A" }
            )
            ValidationSteps = @(
                @{ Content = "Verify feature A output" }
            )
            DependsOnIds = @()
        }
    }
} | ConvertTo-Json -Depth 10

$CreateResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/mcp" `
    -Method Post `
    -ContentType "application/json" `
    -Body ($CreatePayload | ConvertTo-Json -Depth 10)

Write-Host "MCP CreateTicket response:"
$CreateResponse | ConvertTo-Json -Depth 10
```

Verify the response contains a valid ticket object with populated fields: Id, Status ("Draft"), Name ("MCP E2E Test Ticket"), Description, ImplementationSteps (2 items), ValidationSteps (1 item), CreatedAt, and UpdatedAt. Record the returned ticket ID as `$McpTicketId` for use in subsequent steps.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 4: Test ReadTicket MCP Tool

- Step 6. Send an HTTP POST request to `/mcp` invoking the `read_ticket` tool with the ticket ID created in Step 5:

```powershell
$ReadPayload = @{
    method = "tools/call"
    params = @{
        name = "read_ticket"
        arguments = @{
            TicketId = $McpTicketId
        }
    }
} | ConvertTo-Json -Depth 5

$ReadResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/mcp" `
    -Method Post `
    -ContentType "application/json" `
    -Body ($ReadPayload | ConvertTo-Json -Depth 5)

Write-Host "MCP ReadTicket response:"
Write-Host "  Id: $($ReadResponse.Id)"
Write-Host "  Name: $($ReadResponse.Name)"
Write-Host "  Status: $($ReadResponse.Status)"
Write-Host "  ImplementationSteps count: $($ReadResponse.ImplementationSteps.Count)"
Write-Host "  ValidationSteps count: $($ReadResponse.ValidationSteps.Count)"
```

Verify the response matches the ticket created in Step 5: same Id, Name, Description, step counts, and non-null audit timestamps. This confirms read consistency between create and read operations via MCP.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 5: Test UpdateTicket MCP Tool

- Step 7. Send an HTTP POST request to `/mcp` invoking the `update_ticket` tool with a partial update (changing only the Name and adding a new implementation step):

```powershell
$UpdatePayload = @{
    method = "tools/call"
    params = @{
        name = "update_ticket"
        arguments = @{
            TicketId = $McpTicketId
            Name = "MCP E2E Test Ticket - Updated"
            ImplementationSteps = @(
                @{ Content = "Implement feature A" },
                @{ Content = "Add tests for feature A" },
                @{ Content = "Deploy feature A to staging" }
            )
        }
    }
} | ConvertTo-Json -Depth 10

$UpdateResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/mcp" `
    -Method Post `
    -ContentType "application/json" `
    -Body ($UpdatePayload | ConvertTo-Json -Depth 10)

Write-Host "MCP UpdateTicket response:"
Write-Host "  Name: $($UpdateResponse.Name)"
Write-Host "  ImplementationSteps count: $($UpdateResponse.ImplementationSteps.Count)"
```

Verify the Name is updated to "MCP E2E Test Ticket - Updated" and that ImplementationSteps now has 3 items (the original 2 plus the new one). Verify that Description, ValidationSteps, Status, and other unchanged fields remain intact — confirming partial update semantics work correctly through MCP.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 6: Test ChangeStatus MCP Tool

- Step 8. Send an HTTP POST request to `/mcp` invoking the `change_status` tool to transition the ticket from "Draft" to "Ready":

```powershell
$ChangeStatusPayload = @{
    method = "tools/call"
    params = @{
        name = "change_status"
        arguments = @{
            TicketId = $McpTicketId
            NewStatus = "Ready"
        }
    }
} | ConvertTo-Json -Depth 5

$ChangeStatusResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/mcp" `
    -Method Post `
    -ContentType "application/json" `
    -Body ($ChangeStatusPayload | ConvertTo-Json -Depth 5)

Write-Host "MCP ChangeStatus response:"
Write-Host "  Status: $($ChangeStatusResponse.Status)"
```

Verify the ticket status is now "Ready". This confirms that config-driven status transition validation works through MCP tools.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 7: Test SearchForTicket MCP Tool

- Step 9. Send an HTTP POST request to `/mcp` invoking the `search_for_ticket` tool with a keyword that should match the test ticket:

```powershell
$SearchPayload = @{
    method = "tools/call"
    params = @{
        name = "search_for_ticket"
        arguments = @{
            Query = "MCP E2E"
        }
    }
} | ConvertTo-Json -Depth 5

$SearchResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/mcp" `
    -Method Post `
    -ContentType "application/json" `
    -Body ($SearchPayload | ConvertTo-Json -Depth 5)

Write-Host "MCP SearchForTicket response:"
Write-Host "  Results count: $($SearchResponse.Count)"
$SearchResponse | ForEach-Object { Write-Host "  - Id: $($_.Id), Name: $($_.Name), Status: $($_.Status)" }
```

Verify the search returns at least one result matching the test ticket (by name containing "MCP E2E"). Verify that results are summary data only (no step details included), confirming the SearchForTicket tool correctly returns lightweight SummaryTicket objects as specified in the system design.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 8: Test Error Handling - Invalid Status Transition

- Step 10. Send an HTTP POST request to `/mcp` invoking `change_status` with an invalid transition (e.g., "Ready" → "Draft", which should be rejected by the config-driven status workflow):

```powershell
$InvalidStatusPayload = @{
    method = "tools/call"
    params = @{
        name = "change_status"
        arguments = @{
            TicketId = $McpTicketId
            NewStatus = "Draft"
        }
    }
} | ConvertTo-Json -Depth 5

try {
    $InvalidStatusResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/mcp" `
        -Method Post `
        -ContentType "application/json" `
        -Body ($InvalidStatusPayload | ConvertTo-Json -Depth 5)
    
    Write-Host "Error response received (expected):"
    $InvalidStatusResponse | ConvertTo-Json -Depth 5
}
catch {
    Write-Host "HTTP error occurred (status: $_.Exception.Response.StatusCode)"
}
```

Verify the response contains an error structure with `error = true` and a descriptive message explaining that the status transition is not allowed per configuration. This confirms that MCP tool errors are properly structured and map to ProblemDetails-compatible format as required by the system design specification (section 7).

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 9: Test Error Handling - Non-Existent Ticket Read

- Step 11. Send an HTTP POST request to `/mcp` invoking `read_ticket` with a non-existent ticket ID (e.g., 99999):

```powershell
$NotFoundPayload = @{
    method = "tools/call"
    params = @{
        name = "read_ticket"
        arguments = @{
            TicketId = 99999
        }
    }
} | ConvertTo-Json -Depth 5

$NotFoundResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/mcp" `
    -Method Post `
    -ContentType "application/json" `
    -Body ($NotFoundPayload | ConvertTo-Json -Depth 5)

Write-Host "Read non-existent ticket response:"
$NotFoundResponse | ConvertTo-Json -Depth 5
```

Verify the response contains an error structure with `error = true` and a message indicating the ticket was not found. This confirms that MCP tools handle missing resources gracefully without throwing unhandled exceptions.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 10: Cross-Layer Verification - Read via REST API

- Step 12. Verify that the ticket created via MCP is visible through the standard REST API endpoint by sending a GET request to `/api/tickets/{id}`:

```powershell
$RestReadResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/api/tickets/$McpTicketId" `
    -Method Get

Write-Host "REST API read of MCP-created ticket:"
Write-Host "  Id: $($RestReadResponse.Id)"
Write-Host "  Name: $($RestReadResponse.Name)"
Write-Host "  Status: $($RestReadResponse.Status)"
```

Verify the REST API returns the same ticket data (updated name, status "Ready", correct step counts). This confirms that MCP tool operations correctly persist to the shared SQLite database and are visible through both communication channels.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 11: Test DeleteTicket MCP Tool

- Step 13. Send an HTTP POST request to `/mcp` invoking `delete_ticket` to remove the test ticket:

```powershell
$DeletePayload = @{
    method = "tools/call"
    params = @{
        name = "delete_ticket"
        arguments = @{
            TicketId = $McpTicketId
        }
    }
} | ConvertTo-Json -Depth 5

$DeleteResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/mcp" `
    -Method Post `
    -ContentType "application/json" `
    -Body ($DeletePayload | ConvertTo-Json -Depth 5)

Write-Host "MCP DeleteTicket response:"
Write-Host "  success: $($DeleteResponse.success)"
```

Verify the response contains `success = true` confirming successful deletion. Then verify that a subsequent GET request to `/api/tickets/$McpTicketId` returns HTTP 404, confirming the ticket was actually removed from the database.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 12: Stop the API Application

- Step 14. Stop the AppHost by pressing `Ctrl+C` in the terminal where it is running. Verify graceful shutdown (check console output for any errors during disposal of services and context).
- Relevant Skills: best-practices-dotnet-web-api

## Verification

- Verification Step 1. **Build verification:** Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. The API project must compile cleanly before testing.

- Verification Step 2. **CreateTicket tool execution:** The MCP create_ticket call returns a valid ticket object with all expected fields (Id, Status, Name, Description, ImplementationSteps, ValidationSteps, DependsOnIds, CreatedAt, UpdatedAt). The returned ticket has correct step counts matching the input payload.

- Verification Step 3. **ReadTicket tool consistency:** The read_ticket call for the same ID returns data consistent with what was created — confirming MCP read operations reflect persisted state correctly.

- Verification Step 4. **UpdateTicket partial semantics:** After a partial update via MCP, only the specified fields change while unspecified fields remain intact. ImplementationSteps count increases from 2 to 3; Name is updated; Description and ValidationSteps are unchanged.

- Verification Step 5. **ChangeStatus config-driven validation:** Valid status transitions (Draft → Ready) succeed with correct new status in response. Invalid transitions (Ready → Draft) return a structured error with `error = true` and descriptive message, confirming config-driven workflow enforcement works through MCP.

- Verification Step 6. **SearchForTicket summary-only results:** The search_for_ticket tool returns lightweight summary data without step details, as specified by the system design. Results correctly match against Name and Description fields using case-insensitive substring matching.

- Verification Step 7. **Cross-layer persistence verification:** A ticket created via MCP is fully visible through the REST API endpoint `GET /api/tickets/{id}`, confirming both communication channels share the same SQLite database with consistent data.

- Verification Step 8. **DeleteTicket cleanup:** The delete_ticket tool removes the ticket from the database; subsequent GET requests return HTTP 404, confirming cascade deletion of steps works correctly through MCP.

## Depends On
PH15-T03 (End-to-End Test: Create Ticket via API) — the REST API must be fully functional and the database schema must exist before testing MCP tool integration.

## References
- [Model Context Protocol Specification](https://modelcontextprotocol.io/) - Official MCP specification defining streamable HTTP transport, tool calling semantics, and JSON-RPC message format used by the MCP server.
- [ModelContextProtocol.AspNetCore NuGet Package](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore) - Pre-release SDK package providing `[McpServerToolType]` and `[McpServerTool]` attributes for tool registration in ASP.NET Core applications.
- Consideration: The MCP streamable HTTP transport uses a single POST endpoint at `/mcp`. Tool invocation is done via JSON-RPC-style messages with `method: "tools/call"` and the tool name in `params.name`. This differs from standard REST API patterns where each operation has its own URL path.
- Consideration: The MCP SDK is a pre-release package. The abstraction layer (`IMcpAbstraction` / `McpAbstraction`) was designed to isolate the codebase from SDK API changes, but currently the tools in [`TicketMcpTool.cs`](SimpleTicketSystem.Api/Mcp/TicketMcpTool.cs) use direct `[McpServerTool]` attributes. If the SDK evolves significantly, these attribute-based definitions may need migration.
- Evaluation: Using raw HTTP POST requests via PowerShell's `Invoke-RestMethod` for MCP testing rather than a dedicated MCP client library, because this avoids adding test dependencies and directly validates the transport layer at the protocol level. A full MCP client integration would be tested in a separate ticket if AI agent integration is added later.
- Evaluation: The [`McpResponseHelper.cs`](SimpleTicketSystem.Api/Mcp/McpResponseHelper.cs) class creates error responses as anonymous objects `{error, message}`. While functional, this does not strictly conform to RFC 7807 ProblemDetails format (`type`, `title`, `status`, `detail`). Future improvement: update McpResponseHelper to produce proper ProblemDetails JSON structure for full compliance with the system design requirement that "MCP error responses MUST map cleanly to ProblemDetails structure".

## Technology
C#, .NET 10, ASP.NET Core Minimal API, ModelContextProtocol.AspNetCore, MCP Streamable HTTP Transport, Entity Framework Core, SQLite, PowerShell Invoke-RestMethod, JSON-RPC, RFC 7807 ProblemDetails
