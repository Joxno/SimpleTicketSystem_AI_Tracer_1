# End-to-End Test: Create Ticket via API

## Ticket ID
PH15-T03

## Ticket Title
End-to-End Verification: Create a Ticket with Steps and Dependencies via the REST API

## Description & Scope

Perform an end-to-end integration test that creates a ticket through the REST API endpoint `POST /api/tickets`, including implementation steps, validation steps, and dependency references. After creation, verify that the ticket persists correctly in the SQLite database with all relationships (steps, dependencies) intact and properly linked. This validates the full data flow from HTTP request → controller → service layer → EF Core transaction → SQLite storage.

**In Scope:**
- Start the API application via Aspire AppHost or direct `dotnet run`
- Send a POST request to `/api/tickets` with a complete payload including Name, Description, ImplementationSteps, ValidationSteps, and DependsOnIds
- Verify HTTP response is 201 Created with correct TicketDetailDto structure
- Query the SQLite database directly to verify ticket record exists with correct fields
- Verify step records exist in the Steps table with correct TPH discriminator values (ImplementationStep / ValidationStep)
- Verify dependency records exist in the TicketDependencies junction table with correct SourceTicketId and TargetTicketId

**Out of Scope:**
- Testing via MCP tools (covered by PH15-T04)
- Frontend UI testing (covered by PH15-T05)
- Error path testing (e.g., invalid dependencies, circular dependency detection — these are covered in service layer unit tests from Phase 6)

## Implementation Steps

### Phase 1: Prepare Test Environment

- Step 1. Ensure the API project builds cleanly by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the solution root directory. Confirm zero compilation errors and no warnings treated as errors.
- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

- Step 2. Verify that the AppData directory exists at the expected absolute path by checking `Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData")` resolves correctly. Run a quick PowerShell check: `Test-Path "$PWD/AppData"` from within `SimpleTicketSystem.Api/`. If the directory does not exist, create it manually with `New-Item -ItemType Directory -Force -Path "AppData"`.
- Relevant Skills: design-architecture-configuration

### Phase 2: Start the API Application

- Step 3. Start the Aspire AppHost from the solution root by running `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj`. This will launch both the Api and Frontend projects with their configured ports. Wait for startup to complete (check console output for "Now listening on:" messages).
- Relevant Skills: best-practices-dotnet-web-api

- Step 4. Identify the API base URL from the AppHost console output. Look for the line indicating the Api project's HTTP endpoint (e.g., `http://localhost:5000` or similar). Record this URL as `$ApiBaseUrl` for use in subsequent test requests.
- Relevant Skills: best-practices-dotnet-web-api

### Phase 3: Create a Target Dependency Ticket (Prerequisite)

- Step 5. Before creating the main test ticket with dependencies, first create a simple "parent" ticket that will serve as a dependency target. Send a POST request to `$ApiBaseUrl/api/tickets` using PowerShell's `Invoke-RestMethod`:

```powershell
$ApiBaseUrl = "http://localhost:5000"  # Adjust based on actual port from Step 4

$ParentPayload = @{
    Name = "Parent Dependency Ticket"
    Description = "A prerequisite ticket used as a dependency target for e2e testing."
    Status = "Draft"
    ImplementationSteps = @(
        @{ Content = "Step content for parent ticket" }
    )
    ValidationSteps = @()
    DependsOnIds = @()
} | ConvertTo-Json -Depth 5

$ParentResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/api/tickets" `
    -Method Post `
    -ContentType "application/json" `
    -Body $ParentPayload

Write-Host "Parent ticket created with Id: $($ParentResponse.Id)"
```

Record the returned `$ParentResponse.Id` value as `$ParentTicketId` for use in Step 6.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 4: Create the Main Test Ticket with Steps and Dependencies

- Step 6. Send a POST request to create the main test ticket that includes both implementation steps, validation steps, and a dependency reference to the parent ticket created in Step 5:

```powershell
$MainPayload = @{
    Name = "E2E Integration Test Ticket"
    Description = "This ticket is created as part of end-to-end integration testing for PH15-T03."
    Status = "Draft"
    ImplementationSteps = @(
        @{ Content = "Implement core feature logic" },
        @{ Content = "Add unit tests for the feature" }
    )
    ValidationSteps = @(
        @{ Content = "Verify output matches expected result" }
    )
    DependsOnIds = @($ParentTicketId)
} | ConvertTo-Json -Depth 5

$MainResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/api/tickets" `
    -Method Post `
    -ContentType "application/json" `
    -Body $MainPayload

Write-Host "Main ticket created with Id: $($MainResponse.Id)"
```

Verify the response status code is 201 (CreatedAtAction) and that `$MainResponse` contains a valid TicketDetailDto with populated fields including Id, Status, Name, Description, ImplementationSteps, ValidationSteps, DependsOnIds, CreatedAt, and UpdatedAt.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 5: Verify Database Persistence via Direct Query

- Step 7. Open a PowerShell session and use the `sqlite3` command-line tool (or EF Core's database path) to query the SQLite database directly. The database file is located at `$PWD/AppData/tickets.db`. Run the following queries to verify data integrity:

```powershell
# Check ticket record exists with correct fields
sqlite3 AppData/tickets.db "SELECT Id, Status, Name, Description, CreatedAt, UpdatedAt FROM Tickets WHERE Name = 'E2E Integration Test Ticket';"

# Verify implementation steps exist with correct TPH discriminator
sqlite3 AppData/tickets.db "SELECT s.Id, s.Content, s.StepType FROM Steps s JOIN Tickets t ON s.TicketId = t.Id WHERE t.Name = 'E2E Integration Test Ticket' AND s.StepType = 'ImplementationStep';"

# Verify validation steps exist with correct TPH discriminator
sqlite3 AppData/tickets.db "SELECT s.Id, s.Content, s.StepType FROM Steps s JOIN Tickets t ON s.TicketId = t.Id WHERE t.Name = 'E2E Integration Test Ticket' AND s.StepType = 'ValidationStep';"

# Verify dependency record exists in junction table
sqlite3 AppData/tickets.db "SELECT SourceTicketId, TargetTicketId FROM TicketDependencies WHERE SourceTicketId = (SELECT Id FROM Tickets WHERE Name = 'E2E Integration Test Ticket');"
```

Confirm that:
- The ticket row has the expected Status ("Draft"), Name, Description, and non-null CreatedAt/UpdatedAt timestamps.
- Two ImplementationStep records exist with StepType = "ImplementationStep" matching the step contents from the payload.
- One ValidationStep record exists with StepType = "ValidationStep" matching the step content from the payload.
- One TicketDependencies row links SourceTicketId (main ticket) to TargetTicketId (parent ticket).

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 6: Verify via API GET Endpoint (Cross-Check)

- Step 8. Use the API's GET endpoint to retrieve the created ticket and cross-check that the response matches what was stored in the database:

```powershell
$MainTicketId = $MainResponse.Id
$GetResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/api/tickets/$MainTicketId" `
    -Method Get

Write-Host "Retrieved ticket:"
Write-Host "  Id: $($GetResponse.Id)"
Write-Host "  Name: $($GetResponse.Name)"
Write-Host "  Status: $($GetResponse.Status)"
Write-Host "  ImplementationSteps count: $($GetResponse.ImplementationSteps.Count)"
Write-Host "  ValidationSteps count: $($GetResponse.ValidationSteps.Count)"
Write-Host "  DependsOnIds: $($GetResponse.DependsOnIds -join ', ')"
```

Verify that the GET response matches the creation payload: correct step counts, correct dependency IDs, and matching field values. This confirms the full round-trip from POST → DB storage → GET retrieval works correctly.

- Relevant Skills: best-practices-dotnet-web-api

### Phase 7: Clean Up Test Data

- Step 9. Delete both test tickets to keep the database clean for subsequent end-to-end tests (PH15-T04, PH15-T05):

```powershell
Invoke-RestMethod -Uri "$ApiBaseUrl/api/tickets/$MainTicketId" -Method Delete
Invoke-RestMethod -Uri "$ApiBaseUrl/api/tickets/$ParentTicketId" -Method Delete
```

Verify both return HTTP 204 No Content (successful deletion). Note: delete the main ticket first since it depends on the parent ticket; deleting the parent first would fail due to dependent-check protection in the service layer.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 8: Stop the API Application

- Step 10. Stop the AppHost by pressing `Ctrl+C` in the terminal where it is running. Verify graceful shutdown (check console output for any errors during disposal).
- Relevant Skills: best-practices-dotnet-web-api

## Verification

- Verification Step 1. **Build verification:** Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. The API project must compile cleanly before testing.

- Verification Step 2. **HTTP response verification:** The POST /api/tickets request returns HTTP 201 Created with a Location header pointing to `/api/tickets/{id}`. The response body contains a valid TicketDetailDto with all expected fields populated (Id, Status, Name, Description, ImplementationSteps, ValidationSteps, DependsOnIds, CreatedAt, UpdatedAt).

- Verification Step 3. **Database persistence verification:** Direct SQLite query confirms the ticket record exists in the Tickets table with correct field values. The Steps table contains exactly 2 rows with StepType="ImplementationStep" and 1 row with StepType="ValidationStep", all linked to the ticket via TicketId foreign key.

- Verification Step 4. **Dependency relationship verification:** The TicketDependencies junction table contains a row linking SourceTicketId (main ticket) to TargetTicketId (parent ticket), confirming the dependency was stored correctly.

- Verification Step 5. **Round-trip verification:** GET /api/tickets/{id} returns data matching what was posted, confirming the full create → store → retrieve pipeline works end-to-end without data loss or corruption.

## Depends On
PH15-T02 (Create AppData Directory on Startup) — the database directory must exist before API startup so that SQLite can create the database file at the correct path.

## References
- [ASP.NET Core Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis) - Reference for HTTP endpoint patterns and response codes used in the TicketsController.
- [Entity Framework Core SQLite Provider](https://learn.microsoft.com/en-us/ef/core/providers/sqlite/) - Documentation for SQLite-specific EF Core configuration including WAL mode.
- [SQLite Command Line Tool](https://www.sqlite.org/cli.html) - Used for direct database inspection during verification steps.
- Consideration: The test creates real data in the production database. Always clean up after testing (Step 9) to avoid polluting the database with test artifacts that could interfere with subsequent end-to-end tests.
- Consideration: If `sqlite3` is not available on the system, use PowerShell with `System.Data.SQLite` or inspect the database file using a SQLite browser tool like DB Browser for SQLite as an alternative verification method.
- Evaluation: Using PowerShell's `Invoke-RestMethod` instead of `curl` for test requests because this is a Windows-first development environment and PowerShell provides native JSON serialization that matches the API's expected request format more reliably than manual curl JSON construction.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, Entity Framework Core, SQLite, REST API, HTTP POST/GET, TPH Inheritance, Azure Aspire, PowerShell Invoke-RestMethod
