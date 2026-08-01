# Implementation Plan: SimpleTicketSystem

* Based On: [system_design_specification.md](system_design_specification.md)
* Date: 2026-07-28

---

## Implementation Phases

### Phase 1: Solution and Project Scaffolding

**Objective:** Create the .NET solution with all four projects (Api, Frontend, AppHost, ServiceDefaults) configured for Aspire hosting. Establish project references and basic structure.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH1-T01 | Create Solution File | Create `SimpleTicketSystem.sln` with .NET 10 target framework | Solution opens in Visual Studio / VS Code without errors | — |
| PH1-T02 | Create Api Project | Add ASP.NET Core Minimal API project (`SimpleTicketSystem.Api`) to solution, targeting .NET 10 | Project builds successfully | PH1-T01 |
| PH1-T03 | Create Frontend Project | Add Blazor WebAssembly standalone project (`SimpleTicketSystem.Frontend`) to solution, targeting .NET 10 | Project builds successfully | PH1-T01 |
| PH1-T04 | Create AppHost Project | Add Aspire AppHost project (`SimpleTicketSystem.AppHost`) to solution with references to Api and Frontend | AppHost builds and can reference child projects | PH1-T02, PH1-T03 |
| PH1-T05 | Create ServiceDefaults Project | Add class library (`SimpleTicketSystem.ServiceDefaults`) targeting .NET 10, add as project reference from Api and AppHost | Library builds; Api and AppHost compile against it | PH1-T04 |
| PH1-T06 | Configure Aspire References | Add `Aspire.Hosting.AppHost` NuGet to AppHost; register Api and Frontend in `AppHost.cs` via `AddProject()` | AppHost starts both projects via `dotnet run` | PH1-T05 |

---

### Phase 2: ServiceDefaults Shared Library

**Objective:** Establish the shared infrastructure library with OpenTelemetry, retry policies, and health check defaults consumed by all projects.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH2-T01 | Add OpenTelemetry Logging Setup | Create extension method in ServiceDefaults that configures OTLP logging export for ASP.NET Core apps | Logs appear in Aspire Dashboard when Api runs | PH1-T06 |
| PH2-T02 | Add OpenTelemetry Tracing Setup | Create extension method that configures OTLP tracing export with activity source registration | Traces appear in Aspire Dashboard for API requests | PH2-T01 |
| PH2-T03 | Add OpenTelemetry Metrics Setup | Create extension method that configures OTLP metrics export | Metrics visible in Aspire Dashboard | PH2-T02 |
| PH2-T04 | Implement EF Core Retry Policy | Define `RetryPolicyExtensions` class with exponential backoff + jitter for SQLite transient errors (3 retries, max 2s delay) | Policy is registered and applied to DbContext; "database locked" triggers retry | PH1-T06 |
| PH2-T05 | Add Health Check Registration | Create extension method that registers default health checks (EF Core DB check) | `/health` endpoint returns healthy when DB is accessible | PH2-T04 |

---

### Phase 3: Domain Models and DTOs

**Objective:** Define the core domain entities (Ticket, Step, TicketDependency) and all request/response DTOs following Clean Architecture principles.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH3-T01 | Create Ticket Entity | Define `Ticket` class with properties: Id, Status, Name, Description, ImplementationSteps, ValidationSteps, Dependencies, CreatedAt, UpdatedAt | Class compiles; navigation properties are properly typed | PH1-T02 |
| PH3-T02 | Create Step Entity | Define `Step` class with properties: Id, TicketId, Content, RequiredSkills. Add discriminator property for EF Core inheritance mapping | Class compiles; StepType discriminator is present | PH3-T01 |
| PH3-T03 | Create ImplementationStep/ValidationStep Entities | Derive `ImplementationStep` and `ValidationStep` from `Step` for EF Core TPH discrimination | Classes compile as subclasses of Step | PH3-T02 |
| PH3-T04 | Create TicketDependency Entity | Define junction table entity with SourceTicketId, TargetTicketId (composite key) | Class compiles; composite key is defined via data annotations or fluent API readiness | PH3-T01 |
| PH3-T05 | Create SummaryTicketDto | Define lightweight DTO for list/search results: Id, Status, Name, Description (truncated), DependsOnIds | DTO compiles; excludes step details | PH3-T04 |
| PH3-T06 | Create TicketDetailDto | Define full ticket DTO with all properties including ImplementationSteps, ValidationSteps, audit timestamps | DTO compiles and matches API response shape from SDS section 6.1 | PH3-T05 |
| PH3-T07 | Create CreateTicketRequestDto | Define request DTO for POST: Name (required), Description?, Status?, ImplementationSteps?, ValidationSteps?, DependsOnIds? | DTO compiles; required fields are marked with validation attributes | PH3-T06 |
| PH3-T08 | Create UpdateTicketRequestDto | Define partial-update request DTO where all fields are nullable/optional | DTO compiles; no required field constraints | PH3-T07 |
| PH3-T09 | Create StepRequestDto | Define lightweight step input DTO: Content (required, non-empty), RequiredSkills? | DTO compiles; Content has `[Required]` and non-empty validation | PH3-T08 |

---

### Phase 4: Data Access Layer

**Objective:** Implement EF Core DbContext with SQLite provider, WAL mode configuration, TPH step mapping, and initial migration.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH4-T01 | Add EF Core SQLite NuGet Packages | Add `Microsoft.EntityFrameworkCore.Sqlite` and design-time package to Api project | Packages restore without conflict | PH3-T09 |
| PH4-T02 | Create AppDbContext | Define DbContext with DbSets for Ticket, Step, TicketDependency. Accept connection string in constructor | Context compiles; accepts DI injection | PH4-T01 |
| PH4-T03 | Configure TPH Discriminator for Steps | Use `HasDiscriminator()` to map StepType column; configure ImplementationStep and ValidationStep derived types | EF Core model builds correctly with discriminator column | PH4-T02 |
| PH4-T04 | Configure Ticket Relationships | Fluent API: cascade delete on Steps, many-to-many via TicketDependencies junction table, composite key on dependencies | Model validates with `context.Model.GetEntityTypes()` check | PH4-T03 |
| PH4-T05 | Configure Value Generators for Audit Fields | Auto-set CreatedAt on add; auto-update UpdatedAt on every modification using EF Core value generators or SaveChanges override | New tickets get timestamps; updates refresh UpdatedAt | PH4-T04 |
| PH4-T06 | Configure Indexes via Fluent API | Add indexes on Steps.TicketId, Tickets.Status, TicketDependencies.TargetTicketId | Migration includes CREATE INDEX statements | PH4-T05 |
| PH4-T07 | Create Initial EF Core Migration | Run `dotnet ef migrations add InitialCreate` to generate migration files | Migration compiles; applies cleanly against empty DB | PH4-T06 |
| PH4-T08 | Configure DbContext Registration in Program.cs | Register AppDbContext with connection string from config; apply retry policy from ServiceDefaults; enable WAL mode via connection string | App starts and can read/write to SQLite database | PH4-T07, PH2-T04 |

---

### Phase 5: Configuration Management

**Objective:** Define appsettings.json structure with status workflow, CORS, backup settings, and connection strings.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH5-T01 | Create appsettings.json Structure | Add ConnectionStrings, CORS, TicketWorkflow (DefaultStatus, ValidStatuses, Transitions), Backup sections matching SDS section 10.3 | JSON is valid; keys match expected configuration paths | PH4-T08 |
| PH5-T02 | Create Configuration Model Classes | Define strongly-typed config classes: `TicketWorkflowConfig`, `BackupConfig` for Options pattern binding | Classes compile; bindable via `IOptions<T>` | PH5-T01 |
| PH5-T03 | Register Configuration in Program.cs | Add `builder.Services.Configure<TicketWorkflowConfig>()` and similar for BackupConfig | Config values are accessible at runtime via DI | PH5-T02 |

---

### Phase 6: Service Layer Implementation

**Objective:** Build the business logic layer (ITicketService / TicketService) implementing all CRUD operations, status transitions, dependency validation, and circular dependency detection within atomic transactions.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH6-T01 | Define ITicketService Interface | Declare interface methods: CreateAsync, UpdateAsync, DeleteAsync, GetByIdAsync, GetAllAsync, SearchAsync, ChangeStatusAsync | Interface compiles; method signatures match expected operations | PH5-T03 |
| PH6-T02 | Implement TicketService Skeleton | Create TicketService class implementing ITicketService with DI for AppDbContext and configuration | Service registers in DI container; compiles cleanly | PH6-T01 |
| PH6-T03 | Implement CreateTicketAsync - Basic Flow | Insert new ticket with steps, set CreatedAt/UpdatedAt, save changes. Validate Name is required, Steps have non-null/non-empty Content | Unit test: create ticket succeeds with valid data | PH6-T02 |
| PH6-T04 | Implement CreateTicketAsync - Dependency Validation | After basic flow, validate DependsOnIds reference existing tickets; reject invalid IDs with ProblemDetails-compatible error | Unit test: creation fails when dependsOn references non-existent ID | PH6-T03 |
| PH6-T05 | Implement Circular Dependency Detection | Within transaction boundary: build dependency graph after proposed insert; detect cycles via DFS/BFS; rollback on cycle detection | Unit test: creating ticket depending on itself (indirectly) is rejected atomically | PH6-T04 |
| PH6-T06 | Implement UpdateTicketAsync - Partial Update Flow | Apply only provided fields from DTO; update steps by replacing collections; refresh UpdatedAt timestamp | Unit test: partial update changes only specified fields, others unchanged | PH6-T05 |
| PH6-T07 | Implement UpdateTicketAsync - Dependency Validation + Circular Check | Same dependency validation and circular detection as create, but account for existing dependencies being replaced | Unit test: update with circular deps is rejected atomically | PH6-T06 |
| PH6-T08 | Implement DeleteTicketAsync - Dependent Check | Before delete, query TicketDependencies for reverse references; reject deletion if dependents exist | Unit test: cannot delete ticket that others depend on | PH6-T07 |
| PH6-T09 | Implement ChangeStatusAsync with Config-Driven Validation | Load valid transitions from config; validate current → new status is allowed; update and save | Unit test: invalid transition (Completed → Draft) rejected; valid one succeeds | PH6-T08 |
| PH6-T10 | Implement GetAllAsync returning SummaryTicketDto | Query tickets, project to SummaryTicketDto with truncated description and dependency IDs | Returns correct summary data without step details | PH6-T09 |
| PH6-T11 | Implement SearchAsync with Case-Insensitive Substring Match | Search across Name and Description fields; return matching SummaryTicketDto objects | Unit test: partial keyword match returns expected tickets | PH6-T10 |
| PH6-T12 | Implement Robust DependsOn Parsing | Handle edge cases: trailing commas, multiple spaces, leading/trailing whitespace, empty strings before validating ticket IDs | Unit test: `"123,"` and `" 123 , 456 "` parse correctly | PH6-T04 |
| PH6-T13 | Register TicketService in DI Container | Add `builder.Services.AddScoped<ITicketService, TicketService>()` in Program.cs | Service is injectable into controllers and MCP tools | PH6-T12 |

---

### Phase 7: REST API Layer (Controllers)

**Objective:** Implement the TicketsController with all CRUD endpoints following SDS section 6.1 specifications including ProblemDetails error responses.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH7-T01 | Add Swagger/OpenAPI NuGet Package | Add `Swashbuckle.AspNetCore` to Api project for API documentation | Swagger UI accessible at `/swagger` | PH6-T13 |
| PH7-T02 | Create TicketsController Base Structure | Define controller class with `[ApiController]`, `[Route("api/tickets")]`; inject ITicketService | Controller compiles; routes are registered | PH7-T01 |
| PH7-T03 | Implement GET /api/tickets (List) | Query parameters: status, search. Return 200 with array of SummaryTicketDto objects | Endpoint returns correct filtered/searched results | PH7-T02 |
| PH7-T04 | Implement GET /api/tickets/{id} (Detail) | Return full TicketDetailDto or 404 ProblemDetails if not found | Returns complete ticket data including steps and audit timestamps | PH7-T03 |
| PH7-T05 | Implement POST /api/tickets (Create) | Accept CreateTicketRequestDto; validate model state; return 201 Created with full ticket DTO or 400 ProblemDetails | Creates ticket correctly; validation errors returned as ProblemDetails | PH7-T04 |
| PH7-T06 | Implement PUT /api/tickets/{id} (Partial Update) | Accept partial UpdateTicketRequestDto; document in Swagger that this is a "Partial Update"; return 200 or 404/400 | Partial update works; omitted fields unchanged; Swagger notes partial semantics | PH7-T05 |
| PH7-T07 | Implement DELETE /api/tickets/{id} | Return 204 No Content on success; 404 if not found; 400 if dependents exist | Ticket deleted; cascade delete of steps verified in DB | PH7-T06 |
| PH7-T08 | Add Global ProblemDetails Error Handler | Register minimal API error handler or middleware that converts unhandled exceptions to RFC 7807 ProblemDetails responses | Unhandled errors return structured ProblemDetails JSON | PH7-T07 |
| PH7-T09 | Configure CORS in Program.cs | Enable CORS per configuration (allow all origins by default); apply to pipeline before endpoints | Frontend can make cross-origin requests to API | PH7-T08, PH5-T01 |

---

### Phase 8: MCP Server Integration

**Objective:** Integrate the Model Context Protocol server with streamable HTTP transport at `/mcp`, exposing tools for AI agent interaction.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH8-T01 | Add MCP SDK NuGet Package | Pin specific pre-release version of `ModelContextProtocol.AspNetCore` in Api project | Package restores without conflict | PH7-T09 |
| PH8-T02 | Create IMcpAbstraction Interface | Define abstraction layer interface around MCP SDK calls to isolate from pre-release API changes | Interface compiles; defines methods for tool registration and invocation | PH8-T01 |
| PH8-T03 | Implement McpAbstraction Class | Implement IMcpAbstraction wrapping actual MCP SDK calls | Abstraction delegates correctly to SDK | PH8-T02 |
| PH8-T04 | Create TicketMcpTool Class with [McpServerToolType] | Define tool class with methods: ReadTicket, CreateTicket, UpdateTicket, DeleteTicket, ChangeStatus, SearchForTicket | Tool class compiles; methods decorated with `[McpServerTool]` attributes | PH8-T03 |
| PH8-T05 | Implement ReadTicket MCP Tool | Accept ticketId parameter; call ITicketService.GetByIdAsync; return full ticket data | Tool returns correct ticket via MCP protocol | PH8-T04 |
| PH8-T06 | Implement CreateTicket MCP Tool | Map JSON Schema parameters to CreateTicketRequestDto; delegate to service layer | Tool creates tickets correctly via MCP | PH8-T05 |
| PH8-T07 | Implement UpdateTicket MCP Tool | Partial update semantics matching API endpoint | Tool updates tickets correctly via MCP | PH8-T06 |
| PH8-T08 | Implement DeleteTicket MCP Tool | Return boolean success indicator or error message | Tool deletes tickets; returns appropriate errors | PH8-T07 |
| PH8-T09 | Implement ChangeStatus MCP Tool | Delegate to service layer for config-driven validation; return updated ticket or descriptive error | Invalid transitions rejected with clear messages | PH8-T08 |
| PH8-T10 | Implement SearchForTicket MCP Tool | Return array of SummaryTicket objects (no step details) | Returns filtered summary results via MCP | PH8-T09 |
| PH8-T11 | Define JSON Schema for MCP Tool Parameters | Create formal JSON Schema objects for each tool to enable auto-generation by AI agent frameworks | Schemas are valid; type enforcement prevents malformed inputs | PH8-T10 |
| PH8-T12 | Register MCP Server in Program.cs with Route Isolation | Call `MapMcpServer()` with explicit route metadata (`WithMetadata(new RouteNameMetadata("MCP"))`) to isolate `/mcp` from MVC routes | `/mcp` endpoint works; does not interfere with REST API routes | PH8-T11 |
| PH8-T13 | Map MCP Errors to ProblemDetails Format | Ensure all tool errors produce structured responses compatible with RFC 7807 ProblemDetails | Error responses include type, title, status, detail fields | PH8-T12 |

---

### Phase 9: AppHost Orchestration

**Objective:** Configure the Aspire AppHost project to orchestrate service startup, configuration injection, and dashboard integration.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH9-T01 | Register Api Project in AppHost.cs | Add `AddProject<Projects.Api>()` with appropriate port configuration | API starts when AppHost runs | PH8-T13 |
| PH9-T02 | Register Frontend Project in AppHost.cs | Add `AddProject<Projects.Frontend>()` with appropriate port configuration | Frontend starts when AppHost runs | PH9-T01 |
| PH9-T03 | Configure Connection String Injection | Pass SQLite connection string from AppHost config to Api project via Aspire resource parameters | API receives correct DB path at startup | PH9-T02 |
| PH9-T04 | Enable Aspire Dashboard Integration | Ensure both projects use ServiceDefaults for OTLP export; verify dashboard shows logs, traces, metrics | All telemetry visible in Aspire Dashboard | PH9-T03 |

---

### Phase 10: Backup Service

**Objective:** Implement the automated SQLite backup background service with cross-platform path handling, VACUUM maintenance, and integrity checks.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH10-T01 | Create BackupService Class Structure | Define `IBackupService` interface and implementation as an `IHostedService` in AppHost project | Service compiles; implements StartAsync/StopAsync lifecycle | PH9-T04 |
| PH10-T02 | Implement Periodic Backup Timer | Use `PeriodicTimer` with configurable interval from config (default 30 min) to trigger backup cycle | Timer fires at configured interval | PH10-T01 |
| PH10-T03 | Implement File Copy Logic for DB + WAL + SHM | Copy `.db`, `-wal`, and `-shm` files to timestamped backup directory; handle missing auxiliary files gracefully | All three files copied when present; no crash if WAL/SHM absent | PH10-T02 |
| PH10-T04 | Implement Rolling Retention Policy | Maintain configurable retention count (default 5); delete oldest backups exceeding limit | Only N most recent backups remain in directory | PH10-T03 |
| PH10-T05 | Implement Cross-Platform Path Handling | Use `Path.Combine()` and `Path.DirectorySeparatorChar` for Windows/Linux/macOS compatibility | Service works on both Windows and Linux paths | PH10-T04 |
| PH10-T06 | Implement SQLite VACUUM Command | Run VACUUM at configurable interval (default daily) to reclaim space; execute atomically before file copy | Database size reduces after heavy create/delete cycles | PH10-T05 |
| PH10-T07 | Implement PRAGMA integrity_check | Run integrity check during each backup cycle; log warnings on corruption detection | Integrity issues logged when database is corrupted | PH10-T06 |
| PH10-T08 | Register BackupService in AppHost DI | Add `builder.Services.AddHostedService<BackupService>()` in AppHost Program.cs with config binding | Service starts automatically with AppHost; reads backup config | PH10-T07 |

---

### Phase 11: Blazor WASM Frontend - Foundation

**Objective:** Set up the Blazor WebAssembly project structure, API client service, and basic routing.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH11-T01 | Add MudBlazor NuGet Package | Add `MudBlazor` to Frontend project for UI component library | Package restores; MudBlazor components available in Razor files | PH9-T04 |
| PH11-T02 | Configure MudBlazor in Program.cs | Register MudBlazor services and CSS/JS in `_host.html` or `index.html` | MudBlazor theme renders correctly on startup | PH11-T01 |
| PH11-T03 | Create TicketApiClient Service | Define HTTP client service with methods matching API endpoints; inject base URL from config | Client compiles; can call API endpoints successfully | PH11-T02 |
| PH11-T04 | Add Blazor WebAssembly API Base URL Configuration | Configure `HttpClient` with named client pointing to API backend URL via Aspire configuration | HTTP requests target correct API endpoint | PH11-T03 |
| PH11-T05 | Create AppStateService for State Management | Define service that holds current filter/search state; persists to URL query parameters via NavigationManager | State survives navigation and page refresh | PH11-T04 |
| PH11-T06 | Configure Router for Deep Linking | Override router initialization in Program.cs to parse query params on first load; ensure EditTicket route is defined in App.razor | Deep links work on direct navigation; initial state loaded from URL | PH11-T05 |

---

### Phase 12: Blazor Frontend - Overview Page

**Objective:** Build the main ticket overview page with table display, filtering, searching, and dependency indicators.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH12-T01 | Create Top Menu Bar Component | Display current page context in a top navigation bar; show application name | Renders correctly on all pages | PH11-T06 |
| PH12-T02 | Create Side Navigation Menu | Build side menu with links to Overview and New Ticket pages; explicitly exclude Edit Ticket from menu | Menu renders; EditTicket link is absent | PH12-T01 |
| PH12-T03 | Create Overview.razor Page Structure | Define page at root route `/`; layout includes top menu, side menu, and main content area | Page loads correctly with proper layout | PH12-T02 |
| PH12-T04 | Implement Ticket Table Display | Use MudBlazor `MudTable` to display SummaryTicket data (Id, Status, Name, Description preview) | Tickets render in table format with correct columns | PH12-T03 |
| PH12-T05 | Add Status Filter Dropdown | Add filter control that sets query param `?status=X`; triggers API call on change; state preserved in URL | Filtering works; URL updates; survives page refresh | PH12-T04 |
| PH12-T06 | Add Search Bar with Debounced Input | Implement search input that calls API with debounced requests; results update table dynamically | Search returns matching tickets; no excessive API calls on typing | PH12-T05 |
| PH12-T07 | Display Dependency Indicators in Table | Show visual indicators (icons or badges) for tickets that have dependencies or are depended upon | Dependencies visible at a glance in the table view | PH12-T06 |
| PH12-T08 | Implement Empty State Message | When no tickets exist, display helpful message with guidance to create first ticket | Empty state renders when database is empty | PH12-T07 |

---

### Phase 13: Blazor Frontend - Ticket CRUD Pages

**Objective:** Build the NewTicket and EditTicket pages with form validation, dependency selection dropdown, and API integration.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH13-T01 | Create NewTicket.razor Page Structure | Define page at route `/new-ticket`; include MudBlazor form with fields for Name, Description, Steps, Dependencies | Form renders correctly; all input fields present | PH12-T08 |
| PH13-T02 | Implement Ticket Creation Form Validation | Add client-side validation: Name required (max 200), Step Content non-null/non-empty, max lengths enforced | Invalid form cannot be submitted; errors displayed inline | PH13-T01 |
| PH13-T03 | Add Dynamic Step Input Sections | Allow adding/removing ImplementationSteps and ValidationSteps dynamically in the form | User can add multiple steps of each type | PH13-T02 |
| PH13-T04 | Add Dependency Selection Dropdown | Load existing tickets via API; provide multi-select dropdown for choosing dependency ticket IDs | Dropdown populates with current tickets; selected IDs sent on create | PH13-T03 |
| PH13-T05 | Implement Create Submission Handler | On form submit, call TicketApiClient.CreateAsync; navigate to Overview on success; show error toast on failure | New ticket appears in Overview after creation | PH13-T04 |
| PH13-T06 | Create EditTicket.razor Page Structure | Define page at route `/tickets/{id:int}/edit` in App.razor; load existing ticket data on init | Page loads with pre-filled form data for selected ticket | PH13-T05 |
| PH13-T07 | Implement Edit Form with Pre-Filled Data | Populate all fields from loaded ticket including steps and dependencies; same validation as create form | Existing data renders correctly in form controls | PH13-T06 |
| PH13-T08 | Implement Update Submission Handler | On submit, call TicketApiClient.UpdateAsync; navigate to Overview on success; show error toast on failure | Changes persist and reflect in Overview after edit | PH13-T07 |
| PH13-T09 | Add Delete Confirmation Dialog | In Overview table, add delete button per row with confirmation dialog; call DELETE endpoint on confirm | Ticket removed from list after confirmed deletion | PH13-T08 |

---

### Phase 14: Blazor Frontend - Error Handling and Polish

**Objective:** Implement global error handling, toast notifications, HTTP interceptors, and final UI polish.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH14-T01 | Add MudBlazor Snackbar for Toast Notifications | Register `MudSnackbar` service; create helper method to show success/error/info toasts | Toasts appear on API errors and successful operations | PH13-T09 |
| PH14-T02 | Implement HTTP Error Interceptor in TicketApiClient | Catch failed responses; parse ProblemDetails; display appropriate toast message with error detail | Network/API failures produce user-friendly toast messages | PH14-T01 |
| PH14-T03 | Add Global Error Boundary Component | Wrap app content in error boundary to catch unhandled Blazor errors and show recovery UI | Unhandled exceptions don't crash the entire application | PH14-T02 |
| PH14-T04 | Style Status Badges with Color Coding | Apply distinct colors per status (Draft=gray, Ready=blue, InProgress=orange, Completed=green) using MudBlazor variants | Status values are visually distinguishable in table and forms | PH14-T03 |
| PH14-T05 | Add Loading States for Async Operations | Show loading spinners during API calls on Overview, Create, and Edit pages | UI indicates ongoing operations; prevents double-submission | PH14-T04 |

---

### Phase 15: Runtime Security Check and Final Integration

**Objective:** Implement the runtime security warning at startup, verify end-to-end integration, and perform final testing.

| Ticket ID | Task Name | Description | Verification | Depends On |
|-----------|-----------|-------------|--------------|------------|
| PH15-T01 | Add Runtime Security Warning in Program.cs | Log prominent warning if binding address suggests public exposure (e.g., `0.0.0.0` or `*`) at startup | Warning appears in logs when bound to public addresses | PH14-T05 |
| PH15-T02 | Create AppData Directory on Startup | Ensure `AppData/` directory exists before first DB access; create if missing | Database file created in correct location without errors | PH15-T01 |
| PH15-T03 | End-to-End Test: Create Ticket via API | Use HTTP client or Swagger to create a ticket with steps and dependencies; verify in database | Ticket persists correctly with all relationships intact | PH15-T02 |
| PH15-T04 | End-to-End Test: MCP Tool Integration | Call MCP tools (create_ticket, read_ticket, change_status) via streamable HTTP transport at `/mcp` | Tools execute correctly; errors map to ProblemDetails format | PH15-T03 |
| PH15-T05 | End-to-End Test: Frontend Full Workflow | Create ticket via Blazor UI → edit it → change status → delete it; verify each step reflects in other views | Complete CRUD cycle works through the frontend without errors | PH15-T04 |
| PH15-T06 | Verify Backup Service Creates Backups | Wait for backup interval or trigger manually; verify backup files exist in configured directory with correct naming | Backup files present including WAL/SHM copies when applicable | PH15-T05 |

---

## Key Design Decisions & Constraints

1. **No Authentication:** All endpoints are public by design. Network-level security (firewall, VPC) is the only protection mechanism.
2. **SQLite with WAL Mode:** Chosen for simplicity and zero operational overhead; suitable for < 100 concurrent users.
3. **Junction Table for Dependencies:** `TicketDependencies` table enables efficient SQL joins instead of string parsing for dependency queries.
4. **TPH Inheritance for Steps:** ImplementationSteps and ValidationSteps share the same `Steps` table with a `StepType` discriminator column configured in EF Core.
5. **Partial Update Semantics on PUT:** The PUT endpoint accepts partial updates (not full resource replacement). This is documented in API specs and Swagger.
6. **Config-Driven Status Workflow:** Status values and transitions are defined in `appsettings.json`, not hardcoded enums, allowing changes without recompilation.
7. **MCP Abstraction Layer:** An interface-based abstraction isolates the codebase from pre-release MCP SDK changes.
8. **ProblemDetails for All Errors:** Both REST API and MCP tools use RFC 7807 ProblemDetails format for consistent error handling.
9. **Circular Dependency Detection in Transactions:** Graph traversal validation occurs within a transaction boundary; on cycle detection, the entire transaction is rolled back atomically.
10. **Audit Timestamps:** CreatedAt and UpdatedAt are managed automatically via EF Core value generators.

---

## Technology Stack

### Backend
- **API Framework:** ASP.NET Core Minimal API (.NET 10)
- **Language:** C# (latest stable for .NET 10)
- **Database:** SQLite with WAL mode via Entity Framework Core
- **MCP Server:** ModelContextProtocol.AspNetCore (pinned pre-release version with abstraction layer)

### Frontend
- **Framework:** Blazor WebAssembly (standalone, no SSR)
- **UI Library:** MudBlazor

### Hosting & Orchestration
- **Orchestrator:** .NET Aspire AppHost
- **Telemetry:** OpenTelemetry (logs, traces, metrics via ServiceDefaults)
- **Backup:** Custom hosted service with VACUUM and integrity checks

---

*End of Implementation Plan*
