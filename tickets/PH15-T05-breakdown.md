# End-to-End Test: Frontend Full Workflow

## Ticket ID
PH15-T05

## Ticket Title
End-to-End Verification: Complete CRUD Cycle Through Blazor WebAssembly Frontend UI

## Description & Scope

Perform a manual end-to-end integration test that exercises the complete ticket lifecycle through the Blazor WebAssembly frontend. This validates the full data flow from user interaction in the browser → HTTP request via `TicketApiClient` → ASP.NET Core REST API controller → service layer business logic → EF Core persistence to SQLite, and verifies that each operation's result is correctly reflected across all frontend views (Overview, Edit, Create).

**In Scope:**
- Start the full application stack via Aspire AppHost (Api + Frontend + ServiceDefaults)
- Navigate through the Blazor UI to create a new ticket with implementation steps, validation steps, and optional dependencies
- Verify the created ticket appears in the Overview page (`/`) with correct summary data
- Navigate to the Edit Ticket page (`/tickets/{id}/edit`), modify fields (Name, Description, add/remove steps), and save changes
- Verify updated data reflects correctly in both the Edit view and Overview table
- Change the ticket status through the UI (e.g., Draft → Ready) and verify the transition is applied per config-driven workflow rules
- Delete the test ticket via the delete button with confirmation dialog in the Overview table
- Verify the deleted ticket no longer appears in any frontend view
- Confirm that all operations produce appropriate toast notifications (success/error) via MudBlazor snackbar

**Out of Scope:**
- Automated UI testing (Selenium, Playwright, etc.) — this is a manual verification test
- Performance benchmarking or load testing
- Testing edge cases not covered by the main CRUD flow (e.g., circular dependency detection through UI)
- MCP tool integration testing (covered by PH15-T04)

## Implementation Steps

### Phase 1: Prepare Test Environment

- Step 1. Build the complete solution from the solution root directory to verify all projects compile without errors. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors with no warnings treated as errors.
- Relevant Skills: csharp-code-style, setup-dotnet-project

- Step 2. Verify that the API project's appsettings.json contains valid configuration for TicketWorkflow (status transitions) and Backup settings by inspecting `SimpleTicketSystem.Api/appsettings.json`. Confirm the presence of sections: `ConnectionStrings:DefaultConnection`, `TicketWorkflow` (with `DefaultStatus`, `ValidStatuses`, `Transitions`), and `Backup`.
- Relevant Skills: design-architecture-configuration

- Step 3. Verify that the Frontend project's appsettings.json at `SimpleTicketSystem.Frontend/wwwroot/appsettings.json` exists and contains a configuration key for the API base URL (used by the named HttpClient "Api" registered in Program.cs).
- Relevant Skills: best-practices-blazor-wasm-api-backend, design-architecture-configuration

### Phase 2: Start the Application Stack

- Step 4. Remove any existing SQLite database to ensure a clean test state. Delete the file `SimpleTicketSystem.Api/AppData/tickets.db` and any associated WAL/SHM files (`tickets.db-wal`, `tickets.db-shm`) if they exist, using PowerShell: `Remove-Item -Force -ErrorAction SilentlyContinue "SimpleTicketSystem.Api/AppData/tickets.db"*, "SimpleTicketSystem.Api/AppData/tickets.db-*"`.
- Relevant Skills: design-architecture-configuration

- Step 5. Start the Aspire AppHost from the solution root by running `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj`. Wait for startup to complete — check console output for "Now listening on:" messages for both the Api project (e.g., `http://localhost:5000`) and Frontend project (e.g., `http://localhost:5001`).
- Relevant Skills: best-practices-dotnet-web-api

- Step 6. Record the API base URL (`$ApiBaseUrl`, e.g., `http://localhost:5000`) and Frontend URL (`$FrontendUrl`, e.g., `http://localhost:5001`) from the AppHost console output for use in subsequent test steps.
- Relevant Skills: best-practices-dotnet-web-api

- Step 7. Open a web browser and navigate to `$FrontendUrl`. Verify that the Blazor application loads without JavaScript errors (check browser DevTools Console tab for errors). Confirm the Overview page renders with an empty state message or blank ticket table.
- Relevant Skills: best-practices-blazor-wasm-api-backend, troubleshooting-blazor-wasm

### Phase 3: Create a Ticket via Frontend UI

- Step 8. Navigate to the New Ticket page by clicking the "New Ticket" link in the side navigation menu (or navigate directly to `$FrontendUrl/new-ticket`). Verify that the form renders with input fields for: Name (required), Description, Implementation Steps (dynamic add/remove), Validation Steps (dynamic add/remove), and Dependency Selection dropdown.
- Relevant Skills: best-practices-blazor-wasm-api-backend

- Step 9. Fill in the creation form with test data:
  - **Name:** "E2E Frontend Test Ticket"
  - **Description:** "This ticket was created through the Blazor frontend for end-to-end testing."
  - **Implementation Steps:** Add 2 steps — (1) "Implement core feature", (2) "Write unit tests"
  - **Validation Steps:** Add 1 step — "Verify output matches expected result"
  - **Dependencies:** Leave empty (no dependencies for this test ticket)
  Click the "Create Ticket" / submit button at the bottom of the form.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 10. Verify that after clicking Create, a success toast notification appears via MudBlazor snackbar (or an inline alert). Confirm automatic navigation to the Overview page (`/`). Check browser DevTools Network tab for a successful POST request to `/api/tickets` returning HTTP 201 Created with JSON body containing the created ticket data.
- Relevant Skills: best-practices-blazor-wasm-api-backend

- Step 11. On the Overview page, verify that the newly created ticket "E2E Frontend Test Ticket" appears in the ticket table with correct summary data: Name matches, Status shows "Draft" (or whatever `DefaultStatus` is configured in appsettings.json), and Description preview is visible. Record the displayed ticket ID as `$TestTicketId` for use in subsequent steps.
- Relevant Skills: best-practices-blazor-wasm-api-backend

### Phase 4: Edit the Ticket via Frontend UI

- Step 12. Click on the test ticket row (or an edit button/icon) in the Overview table to navigate to the Edit Ticket page at `/tickets/$TestTicketId/edit`. Verify that the page loads with all form fields pre-populated from the existing ticket data: Name, Description, Implementation Steps (2 items), Validation Steps (1 item), and current status.
- Relevant Skills: best-practices-blazor-wasm-api-backend

- Step 13. Modify the ticket in the edit form:
  - **Name:** Change to "E2E Frontend Test Ticket — Edited"
  - **Description:** Append " — Updated during E2E test."
  - **Implementation Steps:** Add a new step "Deploy to staging environment", resulting in 3 implementation steps total
  - **Validation Steps:** Remove the existing validation step, then add a new one: "Run integration test suite"
  Click the "Save Changes" / update button.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

- Step 14. Verify that after saving, a success toast notification appears. Confirm automatic navigation back to the Overview page (`/`). Check browser DevTools Network tab for a successful PUT request to `/api/tickets/$TestTicketId` returning HTTP 200 OK with updated ticket data in the response body.
- Relevant Skills: best-practices-blazor-wasm-api-backend

- Step 15. On the Overview page, verify that the ticket now displays the updated Name ("E2E Frontend Test Ticket — Edited") and Description preview reflects the appended text. This confirms that partial update semantics work correctly through the frontend — only modified fields changed, unchanged fields (e.g., CreatedAt timestamp) remain intact.
- Relevant Skills: best-practices-blazor-wasm-api-backend

### Phase 5: Change Ticket Status via Frontend UI

- Step 16. Navigate back to the Edit Ticket page for `$TestTicketId`. Locate the status selector (dropdown or button group). Verify that available status options match the `ValidStatuses` configured in `appsettings.json` and that only valid transitions from the current status are offered per the `Transitions` configuration.
- Relevant Skills: design-architecture-configuration

- Step 17. Change the ticket status from "Draft" to "Ready" (or the next valid transition per config). Save the changes. Verify a success toast appears and navigation returns to Overview. Check browser DevTools Network tab for either: (a) a PUT request updating the status field, or (b) a dedicated PATCH/POST to a change-status endpoint — depending on how status change is implemented in the frontend API client.
- Relevant Skills: best-practices-blazor-wasm-api-backend

- Step 18. On the Overview page, verify that the ticket now displays the updated Status ("Ready") with the correct color-coded badge (blue per PH14-T04 styling). This confirms config-driven status workflow validation works end-to-end through the UI.
- Relevant Skills: best-practices-blazor-wasm-api-backend

### Phase 6: Delete the Ticket via Frontend UI

- Step 19. On the Overview page, locate the delete button (icon or text) for the test ticket row. Click it and verify that a confirmation dialog appears (MudBlazor `MudDialog` with confirm/cancel options). This is a safety check to prevent accidental deletion.
- Relevant Skills: best-practices-blazor-wasm-api-backend

- Step 20. Confirm the deletion in the dialog. Verify that a success toast notification appears and the Overview table immediately updates to remove the deleted ticket from the list. Check browser DevTools Network tab for a successful DELETE request to `/api/tickets/$TestTicketId` returning HTTP 204 No Content.
- Relevant Skills: best-practices-blazor-wasm-api-backend

- Step 21. Refresh the browser page (F5 or Ctrl+R) to verify that the deleted ticket does not reappear after a full page reload — confirming that deletion persisted in SQLite and is not just a client-side UI state change.
- Relevant Skills: best-practices-blazor-wasm-api-backend

### Phase 7: Cross-Layer Verification via REST API

- Step 22. Verify that the frontend-created ticket was properly persisted by querying the REST API directly. Use PowerShell to call the list endpoint and confirm no tickets remain (since we deleted the test ticket):

```powershell
$ApiBaseUrl = "http://localhost:5000"  # Adjust based on actual port from Step 6
$ListResponse = Invoke-RestMethod -Uri "$ApiBaseUrl/api/tickets" -Method Get
Write-Host "Total tickets in database: $($ListResponse.Count)"
```

Verify that the ticket count is 0 (or matches any other tickets created during testing), confirming that the full CRUD cycle through the frontend correctly persisted and removed data from SQLite.

- Relevant Skills: best-practices-dotnet-web-api, csharp-code-style

### Phase 8: Verify Telemetry in Aspire Dashboard

- Step 23. Open the Aspire Dashboard (URL shown in AppHost console output, typically `http://localhost:15000`). Navigate to the Traces tab and verify that HTTP request spans are visible for the API calls made during this test session (POST /api/tickets, PUT /api/tickets/{id}, DELETE /api/tickets/{id}). Confirm trace data includes correct duration, status code, and operation name.
- Relevant Skills: best-practices-aspnet-core-telemetry

- Step 24. Navigate to the Logs tab in Aspire Dashboard. Filter by the Api resource and verify that structured logs are present for each API request processed during this test. Confirm that log entries include correlation IDs matching the trace spans from Step 23.
- Relevant Skills: best-practices-aspnet-core-telemetry

## Verification

- Verification Step 1. Application startup: Aspire AppHost starts successfully with both Api and Frontend projects running; no startup errors in console output or browser DevTools Console.
- Verification Step 2. Create ticket: POST /api/tickets returns HTTP 201 Created; new ticket appears in Overview table with correct Name, Status ("Draft"), and step counts (2 implementation, 1 validation).
- Verification Step 3. Edit ticket: PUT /api/tickets/{id} returns HTTP 200 OK; updated fields reflect correctly in both Edit view and Overview table; unchanged fields remain intact confirming partial update semantics.
- Verification Step 4. Status change: Config-driven status transition (Draft → Ready) succeeds; invalid transitions are rejected with appropriate error toast; status badge color updates correctly in Overview.
- Verification Step 5. Delete ticket: DELETE /api/tickets/{id} returns HTTP 204 No Content; confirmation dialog appears before deletion; deleted ticket does not reappear after browser refresh.
- Verification Step 6. Cross-layer persistence: REST API list endpoint confirms SQLite database state matches frontend view — no orphaned or missing data.
- Verification Step 7. Telemetry: Aspire Dashboard shows traces and structured logs for all API requests made during the test; correlation IDs link traces to log entries.

## Depends On
PH15-T04 (MCP Tool Integration E2E Test), PH14-T05 (Frontend Loading States), PH13-T09 (Delete Confirmation Dialog)

## References
- [Blazor WebAssembly Hosting Model](https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models#blazor-webassembly) — Reference for understanding client-side rendering and HTTP communication patterns.
- [ASP.NET Core Minimal API Error Handling](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/error-handling) — ProblemDetails configuration used in the API for consistent error responses.
- [MudBlazor Snackbar Service](https://mudblazor.com/features/snackbar) — Toast notification system used for user feedback on CRUD operations.
- Consideration: Since this is a manual E2E test, ensure the browser DevTools Network tab is open before starting to capture all HTTP requests with their status codes and response bodies for troubleshooting.
- Consideration: The frontend uses a named HttpClient ("Api") configured in Program.cs with BaseAddress from configuration. If Aspire assigns different ports on each run, verify that the API base URL is correctly injected via environment variables.
- Evaluation: Manual E2E testing is chosen over automated UI testing for this project given the small scale (< 100 users) and rapid iteration development model. Future phases may add Playwright integration if regression testing becomes necessary.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core REST API, SQLite, Entity Framework Core, Azure Aspire, OpenTelemetry
