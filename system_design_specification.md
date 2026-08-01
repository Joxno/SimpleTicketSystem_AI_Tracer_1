# System Design Specification

System: SimpleTicketSystem
Revision: 1.0

---

## 1. Overview

The Simple Ticket System is a lightweight ticket management system designed to integrate with AI agents via the Model Context Protocol (MCP). The system provides RESTful API endpoints for CRUD operations on tickets, a Blazor WASM frontend for human interaction, and an MCP server for AI agent integration.

**Key Design Principles:**
- No Authentication or Authorization (explicitly excluded per requirements)
- Simple, maintainable architecture with minimal complexity
- SQLite database for persistent storage with WAL mode enabled
- .NET 10 / C# technology stack
- Aspire-compatible hosting model
- On-premises deployment focus

---

## 2. Architecture Overview

```
┌─────────────────────────────────────────────────────┐
│                  ASP.NET Core App                   │
│                                                     │
│  ┌──────────────┐    ┌──────────────┐              │
│  │   API Layer   │    │  MCP Server  │              │
│  │ (REST Endpoints)│  │ (MCP Tools)  │              │
│  └──────┬───────┘    └──────┬───────┘              │
│         │                    │                      │
│         └────────┬──────────┘                      │
│                  ▼                                 │
│         ┌──────────────┐                          │
│         │  Service Layer│                         │
│         │ (Business Logic)                        │
│         └──────┬───────┘                          │
│                ▼                                  │
│    ┌─────────────────────┐                        │
│    │   Data Access Layer │                       │
│    │  (EF Core + SQLite) │                      │
│    └─────────────────────┘                        │
└─────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────┐
│              Blazor WASM Frontend                   │
│                                                     │
│  Communicates with API via HTTP (CORS enabled)     │
└─────────────────────────────────────────────────────┘
```

**Hosting Model:** Aspire AppHost orchestrates the ASP.NET Core application and Blazor WASM frontend as separate projects within a single solution. SQLite database file is stored locally on disk.

---

## 3. Building Blocks

| Module | Core Responsibilities | Key Business Rules / Logic | Internal Dependencies |
|--------|----------------------|----------------------------|-----------------------|
| **API Layer** | Expose RESTful endpoints for ticket CRUD operations; Handle HTTP requests/responses; Validate input data; Return standardized ProblemDetails errors | - All endpoints are public (no auth) <br> - Return appropriate HTTP status codes <br> - Use RFC 7807 ProblemDetails for all error responses <br> - Validate required fields on create/update <br> - GET endpoints use query parameters, not request body <br> - PUT accepts partial updates (not strict full-resource replacement semantics) — **this deviation is explicitly documented in API documentation** so external consumers understand the behavior | Service Layer, Domain Models, DTOs |
| **MCP Server Module** | Expose tools for AI agents via Model Context Protocol; Translate MCP tool calls to service layer operations; Map errors to ProblemDetails-compatible format | - Tools mirror API functionality <br> - Use streamable HTTP transport at `/mcp` endpoint <br> - Provide clear descriptions for AI agent discovery <br> - Return descriptive errors on invalid status transitions <br> - **MCP error responses MUST map cleanly to ProblemDetails structure** so AI agents can reliably parse failure reasons (e.g., invalid status transitions, circular dependencies) <br> - Pin specific pre-release SDK versions with abstraction layer for future compatibility <br> - Define formal JSON Schema objects for tool parameters to enable auto-generation of correct inputs by AI agent frameworks <br> - **Routing Configuration:** `MapMcpServer()` middleware MUST be registered with explicit endpoint routing to prevent `/mcp` streamable HTTP transport from interfering with standard MVC/WebAPI routes. Use `WithMetadata(new RouteNameMetadata("MCP"))` or equivalent to isolate MCP endpoints from REST API route matching | Service Layer, Domain Models, DTOs |
| **Service Layer** | Business logic for ticket operations; Orchestrate data access; Validate business rules; Parse DependsOn field robustly | - Status transitions validated against configuration (not hardcoded) <br> - Dependencies must reference valid ticket IDs <br> - Cannot delete tickets with dependents <br> - Prevent circular dependencies at creation/update time <br> - **Robust DependsOn parsing:** Handle edge cases including trailing commas (`"123,"`), multiple spaces (`"123,  456"`), leading/trailing whitespace, and empty strings before validating against existing Ticket IDs. Reject null content in steps. <br> - Validate nested step collections (reject null or **empty string** content in steps) <br> - **Circular dependency detection MUST occur within a transaction boundary** — graph traversal validates the proposed change *before* any database writes are committed. If circular dependencies are detected, the entire transaction is rolled back atomically to prevent partial state corruption <br> - **Transaction Management:** Use `IDbContextTransaction` or EF Core implicit transactions carefully during graph traversal validation to avoid deadlocks. All dependency checks and entity modifications MUST be wrapped in a single atomic transaction | Data Access Layer, Domain Models, Configuration |
| **Data Access Layer** | Persist and retrieve ticket data using EF Core; Manage SQLite database context with WAL mode enabled; Handle migrations; Implement retry logic for transient errors | - Use SQLite for local storage with WAL journal mode <br> - Auto-create database on first run <br> - Cascade delete steps when ticket is deleted <br> - Configure EF Core retry policy for "database locked" and transient errors <br> - **EF Core Configuration:** Explicitly configure `StepType` discriminator column to automatically split Steps into ImplementationSteps and ValidationSteps collections in the domain model, eliminating manual filtering in business logic <br> - **Null/Empty Step Handling:** EF Core configuration MUST gracefully handle null steps or empty step collections during entity mapping. When creating tickets without steps, empty arrays (not null references) should be used to prevent runtime mapping exceptions. **Step Content validation rejects both `null` AND empty strings (`""`)** | Domain Models, ServiceDefaults (retry policy) |
| **Domain Models** | Define Ticket and Step entities; Represent business domain concepts | - Ticket has one-to-many relationship with Steps <br> - Status values loaded from configuration at startup <br> - Dependencies stored in junction table for efficient querying <br> - **Audit Fields:** `CreatedAt` (DateTimeOffset) auto-set on creation, `UpdatedAt` (DateTimeOffset) updated on every modification for lifecycle tracking and debugging AI agent actions | None |
| **Blazor WASM Frontend** | Provide GUI for human users; Display tickets in table format; Enable create/edit/delete operations; Preserve filter/search state via URL query parameters; Handle API errors with toast notifications | - Top menu shows current page context <br> - Side menu navigates to Overview and New Ticket pages (Edit Ticket NOT visible) <br> - Edit Ticket page only accessible from Overview <br> - Filter/search state preserved via URL query parameters for bookmarkability and browser navigation support <br> - **Router MUST parse query params on initial application load** — Blazor requires custom `Location` handling or overriding `OnParametersSetAsync` to initialize state from the URL before the first render, ensuring deep links work correctly. Use `NavigationManager` with proper initialization in `Program.cs` and page-level `OnParametersSetAsync` overrides <br> - Display empty states when no tickets exist | API Layer (via HTTP client) |
| **Configuration Management** | Manage application settings via `appsettings.json` and environment variables; Aspire handles configuration injection natively | - SQLite DB path configurable <br> - CORS origins configurable <br> - Status definitions and transition rules externalized to config for flexibility without recompilation | All modules consume configuration |

---

## 4. Domain Entities & DTOs

### 4.1 Ticket Entity

| Property | Type | Description | Constraints |
|----------|------|-------------|------------|
| Id | int | Unique identifier for the ticket | Auto-generated, Primary Key |
| Status | string (configurable values) | Current state of the ticket | Required, Default: Draft (from config) |
| Name | string | Short title/name of the ticket | Required, Max 200 chars |
| Description | string | Detailed description of the ticket | Optional, Max 5000 chars |
| ImplementationSteps | List&lt;Step&gt; | Steps required to implement the solution | Optional, One-to-many relationship. If provided, steps must have non-null and non-empty Content. Empty arrays are allowed but null/empty content in any step is rejected. |
| ValidationSteps | List&lt;Step&gt; | Steps required to validate/verify completion | Optional, One-to-many relationship. Same validation rules as ImplementationSteps. |
| Dependencies | List&lt;TicketDependency&gt; | Tickets this ticket depends on (junction table) | Optional, Many-to-many relationship via TicketDependencies table |
| CreatedAt | DateTimeOffset | Timestamp when the ticket was created | Auto-set on creation, non-nullable |
| UpdatedAt | DateTimeOffset | Timestamp when the ticket was last modified | Auto-updated on every modification, non-nullable |

### 4.2 Step Entity

| Property | Type | Description | Constraints |
|----------|------|-------------|------------|
| Id | int | Unique identifier for the step | Auto-generated, Primary Key |
| Content | string | Description of what action must be done | Required, Max 1000 chars. Cannot be null or empty (`""`). |
| RequiredSkills | string | Comma-separated list of AI skills relevant to the action | Optional, Max 500 chars |

### 4.3 TicketDependency Entity (Junction Table)

| Property | Type | Description | Constraints |
|----------|------|-------------|------------|
| SourceTicketId | int | The ticket that has a dependency | Foreign Key → Tickets.Id |
| TargetTicketId | int | The ticket being depended upon | Foreign Key → Tickets.Id |

**Note:** This junction table enables efficient querying of "which tickets depend on Ticket X" via standard SQL joins, avoiding full-table scans. Both fields form the composite primary key.

### 4.4 SummaryTicket DTO (for search results)

To optimize network traffic for AI agents and improve frontend performance when listing many tickets, a lightweight summary DTO is provided:

| Property | Type | Description |
|----------|------|-------------|
| Id | int | Unique identifier for the ticket |
| Status | string | Current state of the ticket |
| Name | string | Short title/name of the ticket |
| Description | string? | Detailed description (truncated to 200 chars if longer) |
| DependsOnIds | List&lt;int&gt;? | Array of ticket IDs this ticket depends on |

**Note:** SummaryTicket excludes step details. Full ticket data with steps is available via `GET /api/tickets/{id}` or the `read_ticket` MCP tool when needed.

---

## 5. User Stories

| Priority | User Story | Role(s) Involved | Module Focus |
|----------|------------|------------------|--------------|
| High | As a user, I want to view all tickets in a table format so that I can see the current state of work items | Human User | API Layer, Blazor Frontend |
| High | As a user, I want to filter tickets by their properties (status, name, etc.) so that I can find specific tickets quickly | Human User | API Layer, Blazor Frontend |
| High | As a user, I want to search for tickets using a search bar so that I can find tickets by keyword | Human User | API Layer, Blazor Frontend |
| High | As a user, I want the filter and search state to persist when navigating between pages via URL query parameters so that my context is preserved and links are shareable | Human User | Blazor Frontend |
| High | As a user, I want to create a new ticket with all required details so that I can track work items | Human User | API Layer, Blazor Frontend |
| High | As a user, I want to edit an existing ticket's properties so that I can update information as work progresses | Human User | API Layer, Blazor Frontend |
| High | As a user, I want the Edit Ticket page to be hidden from the side menu so that it can only be accessed via direct links from the Overview table | Human User | Blazor Frontend |
| High | As a user, I want to delete a ticket when it is no longer needed so that the system stays clean | Human User | API Layer, Blazor Frontend |
| High | As an AI agent, I want to read ticket details via MCP tools so that I can understand work items | AI Agent | MCP Server Module |
| High | As an AI agent, I want to create tickets via MCP tools so that I can track discovered work | AI Agent | MCP Server Module |
| High | As an AI agent, I want to update ticket properties via MCP tools so that I can modify work items | AI Agent | MCP Server Module |
| High | As an AI agent, I want to delete tickets via MCP tools so that I can clean up completed or invalid items | AI Agent | MCP Server Module |
| High | As an AI agent, I want to change ticket status via MCP tools so that I can progress work through the lifecycle | AI Agent | MCP Server Module |
| High | As an AI agent, I want to search for tickets via MCP tools so that I can find relevant work items efficiently without downloading large payloads with step details | AI Agent | MCP Server Module |
| Medium | As a user, I want clear error messages when creating or updating a ticket with invalid dependencies (non-existent IDs) so that I understand what is wrong and can correct it | Human User | Service Layer, API Layer |
| Medium | As a user, I want clear error messages when attempting to create circular dependencies so that I avoid data integrity issues | Human User | Service Layer, API Layer |
| Medium | As an AI agent, I want MCP tool errors to be structured in ProblemDetails format so that I can reliably parse and respond to failure reasons (e.g., invalid status transitions) | AI Agent | MCP Server Module, Service Layer |
| Medium | As a user, I want the Overview table to visually indicate ticket dependencies (e.g., showing parent/child relationships) so that I can understand work item relationships at a glance | Human User | Blazor Frontend |
| Medium | As a user, when an API error occurs (network failure, server error), I want to see a toast notification or error banner so that I am informed of the problem and can take corrective action | Human User | Blazor Frontend |
| Medium | As a system operator, I want concurrent edits from multiple AI agents or users to be handled safely without data corruption, with clear conflict resolution behavior defined | System Operator / AI Agent / Human User | Service Layer, Data Access Layer |
| **Medium** | **As a user, I want to manage ticket dependencies through the UI (selecting existing tickets via dropdown) so that I can easily link related work items without manually typing IDs** | **Human User** | **Blazor Frontend, API Layer** |
| Low | As a new user, when no tickets exist in the system, I want to see an empty state message with guidance on how to create my first ticket so that I understand what to do next | Human User | Blazor Frontend |
| Low | As an operator/administrator, I want to verify backup integrity periodically so that I can trust the restore process and ensure data safety during disaster recovery scenarios | Operator/Admin | Backup Service, Data Access Layer |

---

## 6. API Endpoints

### 6.1 Ticket CRUD Operations

**Endpoint: GET /api/tickets**
- **Authorization:** None (public)
- **Request:** Query parameters only (no body for GET requests per RESTful standards)
  ```
  ?status=Draft&search=keyword
  ```
- **Search Scope:** The `search` parameter searches across the following fields:
  - `Name` — Full text match
  - `Description` — Full text match
  Both fields are searched using case-insensitive substring matching. Results include tickets where EITHER field contains the search term.
- **Response (200 OK):** Returns array of `SummaryTicket` objects to optimize payload size. Full ticket details available via `/api/tickets/{id}`.
  ```json
  {
    "tickets": [
      {
        "id": "int",
        "status": "string",
        "name": "string",
        "description": "string? (truncated to 200 chars)",
        "dependsOnIds": ["int"]
      }
    ]
  }
  ```

**Endpoint: GET /api/tickets/{id}**
- **Authorization:** None (public)
- **Request:** N/A (path parameter only)
- **Response (200 OK):** Full ticket with all steps.
  ```json
  {
    "id": "int",
    "status": "string",
    "name": "string",
    "description": "string?",
    "implementationSteps": [{"id": "int", "content": "string", "requiredSkills": "string?"}],
    "validationSteps": [{"id": "int", "content": "string", "requiredSkills": "string?"}],
    "dependsOnIds": ["int"],
    "createdAt": "DateTimeOffset (ISO 8601)",
    "updatedAt": "DateTimeOffset (ISO 8601)"
  }
  ```
- **Response (404 Not Found):**
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
    "title": "Not Found",
    "status": 404,
    "detail": "Ticket not found"
  }
  ```

**Endpoint: POST /api/tickets**
- **Authorization:** None (public)
- **Request:**
  ```json
  {
    "name": "string",
    "description": "string?",
    "status": "string? (defaults to configured default status)",
    "implementationSteps": [{"content": "string", "requiredSkills": "string?"}],
    "validationSteps": [{"content": "string", "requiredSkills": "string?"}],
    "dependsOnIds": ["int"]
  }
  ```
- **Response (201 Created):**
  ```json
  {
    "id": "int",
    "status": "string",
    "name": "string",
    "description": "string?",
    "implementationSteps": [{"id": "int", "content": "string", "requiredSkills": "string?"}],
    "validationSteps": [{"id": "int", "content": "string", "requiredSkills": "string?"}],
    "dependsOnIds": ["int"],
    "createdAt": "DateTimeOffset (ISO 8601)",
    "updatedAt": "DateTimeOffset (ISO 8601)"
  }
  ```
- **Response (400 Bad Request):**
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
    "title": "Bad Request",
    "status": 400,
    "errors": {"name": ["Name is required"], ...}
  }
  ```

**Endpoint: PUT /api/tickets/{id}**
- **Authorization:** None (public)
- **Note:** This endpoint accepts partial updates. Fields not provided in the request body will retain their existing values and are NOT nullified or overwritten with default values. Only explicitly provided fields are modified. This deviates from strict RESTful PUT semantics but simplifies the API surface for this system's use case. A dedicated `PATCH` endpoint may be added in future iterations if full REST compliance becomes necessary. **OpenAPI/Swagger documentation MUST clearly mark these endpoints as "Partial Update"** to prevent confusion for developers expecting strict PUT semantics (full resource replacement).
- **Request:**
  ```json
  {
    "name": "string?",
    "description": "string?",
    "status": "string?",
    "implementationSteps": [{"content": "string", "requiredSkills": "string?"}],
    "validationSteps": [{"content": "string", "requiredSkills": "string?"}],
    "dependsOnIds": ["int"]?
  }
  ```
- **Response (200 OK):**
  ```json
  {
    "id": "int",
    "status": "string",
    "name": "string",
    "description": "string?",
    "implementationSteps": [{"id": "int", "content": "string", "requiredSkills": "string?"}],
    "validationSteps": [{"id": "int", "content": "string", "requiredSkills": "string?"}],
    "dependsOnIds": ["int"],
    "createdAt": "DateTimeOffset (ISO 8601)",
    "updatedAt": "DateTimeOffset (ISO 8601)"
  }
  ```
- **Response (404 Not Found):**
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
    "title": "Not Found",
    "status": 404,
    "detail": "Ticket not found"
  }
  ```

**Endpoint: DELETE /api/tickets/{id}**
- **Authorization:** None (public)
- **Request:** N/A (path parameter only)
- **Response (204 No Content):** Empty body on success
- **Response (404 Not Found):**
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
    "title": "Not Found",
    "status": 404,
    "detail": "Ticket not found"
  }
  ```

---

## 7. MCP Server Tools

The MCP server exposes the following tools using streamable HTTP transport at `/mcp`:

| Tool Name | Description | Parameters | Returns |
|-----------|-------------|------------|---------|
| `read_ticket` | Read full details of a specific ticket by ID, including all steps and audit timestamps | `ticketId` (integer) - The ID of the ticket to read | Full Ticket object with all properties, nested steps, CreatedAt, UpdatedAt |
| `create_ticket` | Create a new ticket with specified details | `name` (string), `description` (string, optional), `status` (string, optional, defaults to configured default), `implementationSteps` (array of {content, requiredSkills}, optional), `validationSteps` (array of {content, requiredSkills}, optional), `dependsOnIds` (array of integers, optional) | Created ticket object with assigned ID and audit timestamps |
| `update_ticket` | Update an existing ticket's properties. Accepts partial updates - only provided fields are modified. Omitted fields retain their existing values. | `ticketId` (integer), `name` (string?), `description` (string?, optional), `status` (string?, optional), `implementationSteps` (array of {content, requiredSkills}, optional), `validationSteps` (array of {content, requiredSkills}, optional), `dependsOnIds` (array of integers?, optional) | Updated ticket object with updated audit timestamps |
| `delete_ticket` | Delete a ticket by ID | `ticketId` (integer) - The ID of the ticket to delete | Boolean success indicator or error message |
| `change_ticket_status` | Change the status of an existing ticket. Returns descriptive errors for invalid transitions (e.g., Completed → Draft is not allowed). **This tool delegates directly to the Service Layer** — no business rules are duplicated here. | `ticketId` (integer), `newStatus` (string: valid configured status value) | Updated ticket object with new status and updated audit timestamps, or error message describing why transition failed |
| `search_for_ticket` | Search for tickets by keyword in name or description. Returns summary data only to optimize payload size. Full details available via `read_ticket`. | `query` (string) - Search term to match against name and description fields | Array of **SummaryTicket** objects (excludes step details) |

**MCP Server Configuration:**
- Transport: Streamable HTTP
- Endpoint: `/mcp`
- Tools registered via `[McpServerToolType]` and `[McpServerTool]` attributes
- CORS enabled for browser-based MCP clients
- **Error Mapping:** All MCP tool errors MUST be structured to map cleanly to the ProblemDetails format. This ensures AI agents can reliably parse failure reasons (e.g., invalid status transitions, circular dependencies, non-existent ticket IDs). Error responses include a `detail` field with human-readable explanations and machine-parseable error codes where applicable.
- **SDK Version Management:** Pin specific pre-release versions of `ModelContextProtocol.AspNetCore` in the project file. Implement an abstraction layer (interface-based) around MCP SDK calls to minimize refactoring if the SDK evolves before stable release.
- **JSON Schema Definitions:** Define formal JSON Schema objects for each tool's parameters to enable AI agent frameworks to auto-generate correct inputs without relying solely on natural language descriptions. Strict type enforcement prevents malformed inputs (e.g., string where integer `ticketId` is expected).
- **Routing Isolation:** MCP middleware MUST be registered with explicit route isolation to prevent `/mcp` endpoint from interfering with standard MVC/WebAPI routes. Use `WithMetadata(new RouteNameMetadata("MCP"))` or equivalent configuration.

---

## 8. Data Persistence

### 8.1 Database Technology
- **SQLite** - Lightweight, file-based relational database with WAL mode enabled
- Managed via Entity Framework Core (`Microsoft.EntityFrameworkCore.Sqlite`)
- Database file location: `AppData/tickets.db` (configurable via `appsettings.json`)
- Connection string includes `Mode=ReadWrite;Cache=Shared;Journal Mode=WAL` for improved concurrent read performance

### 8.2 Schema Design

```sql
-- Tickets Table
CREATE TABLE Tickets (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Status TEXT NOT NULL DEFAULT 'Draft',
    Name TEXT NOT NULL CHECK(length(Name) <= 200),
    Description TEXT CHECK(length(Description) <= 5000),
    CreatedAt DATETIME NOT NULL,
    UpdatedAt DATETIME NOT NULL
);

-- Steps Table (shared for both Implementation and Validation steps)
CREATE TABLE Steps (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TicketId INTEGER NOT NULL REFERENCES Tickets(Id) ON DELETE CASCADE,
    StepType TEXT NOT NULL CHECK(StepType IN ('Implementation', 'Validation')),
    Content TEXT NOT NULL CHECK(length(Content) <= 1000),
    RequiredSkills TEXT CHECK(length(RequiredSkills) <= 500)
);

-- TicketDependencies Junction Table (for efficient dependency querying)
CREATE TABLE TicketDependencies (
    SourceTicketId INTEGER NOT NULL REFERENCES Tickets(Id) ON DELETE CASCADE,
    TargetTicketId INTEGER NOT NULL REFERENCES Tickets(Id) ON DELETE CASCADE,
    PRIMARY KEY (SourceTicketId, TargetTicketId),
    CHECK(SourceTicketId != TargetTicketId) -- Prevent self-dependency
);

-- Indexes for performance
CREATE INDEX IX_Steps_TicketId ON Steps(TicketId);
CREATE INDEX IX_Tickets_Status ON Tickets(Status);
CREATE INDEX IX_TicketDependencies_Target ON TicketDependencies(TargetTicketId);
```

**EF Core Configuration Note:** The `StepType` discriminator column is configured in EF Core to automatically split the Steps collection into separate `ImplementationSteps` and `ValidationSteps` properties on the Ticket entity. This eliminates manual filtering logic in the service layer and ensures clean domain model mapping. **Null/Empty step handling MUST be explicitly configured** — when creating tickets without steps, empty arrays (not null references) should be used to prevent runtime mapping exceptions. Step Content validation rejects both `null` AND empty strings (`""`).

### 8.3 Backup Strategy & Automation
- SQLite database file can be copied for backup purposes
- **Critical:** WAL mode generates auxiliary files (`tickets.db-wal` and `tickets.db-shm`) that MUST be backed up alongside the main DB file to prevent corruption during restore
- Deployment scripts or Aspire configuration should explicitly account for these auxiliary files in backup/restore procedures
- Database file should be stored on persistent storage, not ephemeral containers

**Automated Backup Service:**
The `AppHost` project includes a background service that performs periodic backups:
- Copies `.db`, `-wal`, and `-shm` files to a configurable backup directory
- Runs on a configurable schedule (e.g., every 30 minutes)
- Maintains rolling window of recent backups (configurable retention count, default: 5)
- Backup location is configurable via `appsettings.json` in the AppHost project

**SQLite Maintenance:**
The backup service includes periodic database maintenance tasks:
- **VACUUM Command:** Runs periodically to reclaim unused space and prevent database bloat from frequent create/delete operations. Configurable interval (default: daily or after N backups).
- **PRAGMA integrity_check:** Validates database integrity during each backup cycle. Logs warnings if corruption is detected, enabling early intervention.
- Maintenance tasks run atomically before file copying to ensure consistent backup state

**Cross-Platform Path Handling:**
The backup service MUST handle path differences between operating systems correctly:
- **Windows:** Uses backslash separators (`C:\AppData\Backups\`) and supports drive letters
- **Linux/macOS:** Uses forward slash separators (`/var/backups/tickets/`) with no drive letters
- Implementation uses `Path.Combine()` and `Path.DirectorySeparatorChar` for cross-platform compatibility
- Backup directory path is resolved relative to the application base path or an absolute configured path
- Environment variables can override default paths per deployment target

### 8.4 Connection Resilience
EF Core is configured with a retry policy for transient database errors:
- Handles "database is locked" errors common in SQLite under concurrent access
- Implements exponential backoff with jitter (3 retries, max delay 2 seconds)
- Retry policy defined in `ServiceDefaults` project and applied to all EF Core operations

---

## 9. Network Communication

| Component | Protocol | Port | Notes |
|-----------|----------|------|-------|
| ASP.NET Core API + MCP Server | HTTPS/HTTP | Configurable (default: 5000 for HTTP, 5001 for HTTPS) | Single port serves both REST API and MCP endpoints. Routing isolation prevents `/mcp` from interfering with MVC routes. |
| Blazor WASM Frontend | HTTPS/HTTP | Configurable (separate project/port) | Communicates with API via CORS-enabled requests |

**CORS Configuration:**
- Allow all origins (no auth means no security boundary to enforce)
- Allow all headers and methods for simplicity
- Can be restricted in `appsettings.json` if needed

---

## 10. Hosting & Deployment

### 10.1 Aspire Integration
The system is designed to be hostable in .NET Aspire:

```
SimpleTicketSystem.AppHost/          -- Orchestrates services + backup service
SimpleTicketSystem.Api/               -- ASP.NET Core API + MCP Server
SimpleTicketSystem.Frontend/          -- Blazor WASM application
SimpleTicketSystem.ServiceDefaults/   -- Shared configuration, retry policies, and dependencies
```

### 10.2 Deployment Options
- **Windows Server:** Run as Windows Service or IIS-hosted application
- **Linux Server:** Run as systemd service or in Docker container
- **Development:** Use `dotnet run` with Aspire dashboard for local development

### 10.3 Configuration Management
Application configuration is managed via:
- `appsettings.json` - Default settings (DB path, CORS origins, status definitions, transition rules)
- Environment variables - Override defaults at runtime
- Aspire Dashboard - Visualize and manage services during development

Example `appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=AppData/tickets.db;Mode=ReadWrite;Cache=Shared;Journal Mode=WAL"
  },
  "AllowedHosts": "*",
  "CORS": {
    "AllowAllOrigins": true
  },
  "TicketWorkflow": {
    "DefaultStatus": "Draft",
    "ValidStatuses": ["Draft", "Ready", "InProgress", "Completed"],
    "Transitions": [
      {"From": "Draft", "To": "Ready"},
      {"From": "Ready", "To": "InProgress"},
      {"From": "InProgress", "To": "Completed"}
    ]
  },
  "Backup": {
    "Enabled": true,
    "IntervalMinutes": 30,
    "RetentionCount": 5,
    "BackupDirectory": "AppData/Backups",
    "VacuumIntervalDays": 1,
    "RunIntegrityCheck": true
  }
}
```

### ⚠️ SECURITY WARNING & DEPLOYMENT REQUIREMENTS
**Because all endpoints are publicly accessible with zero authentication, deploying this system to a public network or internet-facing environment poses severe security risks.** This system MUST be deployed:
- Behind a firewall with restricted inbound access
- Within a private VPC or isolated network segment
- Restricted via IP whitelisting/network policies at the infrastructure level
- On isolated on-premises networks only

**Runtime Security Check:** The application includes a startup check in `Program.cs` that logs a prominent warning if the configured binding address suggests public exposure (e.g., `0.0.0.0` or `*`). This serves as an additional safeguard to alert operators during deployment configuration.

**Deployment scripts and documentation MUST include explicit warnings about this security constraint.** Operators should be reminded to:
1. Configure firewall rules to restrict access to trusted IPs/subnets only
2. Never expose ports 5000/5001 (or configured alternatives) to the public internet
3. Use network segmentation to isolate the ticket system from untrusted networks
4. Consider reverse proxy with IP-based access control if external access is required

---

## 11. Business Rules & Constraints

### 11.1 Ticket Status Transitions
Valid status transitions are defined in configuration (`appsettings.json`) and loaded at application startup:
```
Draft → Ready → InProgress → Completed
```
- Reverse transitions are NOT allowed (e.g., cannot go from Completed back to Draft)
- Direct jumps between non-adjacent states are NOT allowed (e.g., Draft → InProgress is invalid)
- Status definitions and transition rules can be modified in configuration without recompiling the application

### 11.2 Dependency Rules & Junction Table
- Dependencies are stored in a `TicketDependencies` junction table for efficient querying
- Referenced tickets must exist in the database
- Circular dependencies are prevented at creation/update time with clear error messages
- Deleting a ticket that other tickets depend on will block deletion for safety
- Self-dependencies (ticket depending on itself) are explicitly blocked via CHECK constraint

**Dependency Querying:** The junction table enables efficient SQL queries to find:
- All tickets that Ticket X depends on (forward dependencies)
- All tickets that depend on Ticket X (reverse dependencies / blockers)
This avoids full-table scans and regex matching required by comma-separated string storage.

### 11.3 Validation Rules
- `Name` is required and cannot exceed 200 characters
- `Description` is optional, max 5000 characters
- Step `Content` is required, max 1000 characters per step. **Cannot be null OR empty (`""`).** Both are rejected during validation.
- `RequiredSkills` is optional, comma-separated list
- If steps arrays are provided (ImplementationSteps/ValidationSteps), each step must have non-null and non-empty Content

### 11.4 API Semantics Note
The PUT endpoint accepts partial updates rather than requiring full resource replacement. This simplifies the client implementation and aligns with common usage patterns in this system. **Fields omitted from the request body retain their existing values and are NOT nullified.** A dedicated `PATCH` endpoint may be introduced in future iterations if strict REST compliance becomes necessary for external consumers. **This deviation is explicitly documented in API documentation** so external consumers understand the behavior.

### 11.5 Audit Timestamps
- `CreatedAt` is automatically set when a ticket is first created and never changes
- `UpdatedAt` is automatically updated on every modification (including status changes, step updates, dependency changes)
- Both timestamps are returned in API responses for debugging AI agent actions and tracking ticket lifecycle history

---

## 12. Technology Stack

| Component | Technology | Version/Notes |
|-----------|------------|---------------|
| Backend Framework | ASP.NET Core | .NET 10 |
| Language | C# | Latest stable for .NET 10 |
| Database | SQLite | Via EF Core provider with WAL mode |
| ORM | Entity Framework Core | With SQLite provider and retry policy |
| MCP SDK | ModelContextProtocol.AspNetCore | Pre-release package - pin specific version, use abstraction layer |
| Frontend | Blazor WebAssembly | Standalone, no server-side rendering |
| Hosting Orchestration | .NET Aspire | AppHost project for local dev and deployment |

---

## 13. Project Structure (Recommended)

```
SimpleTicketSystem.sln
├── SimpleTicketSystem.AppHost/          -- Aspire orchestrator + backup service
│   ├── AppHost.cs                        -- Service orchestration
│   └── BackupService.cs                  -- Automated SQLite backup background service with cross-platform path handling, VACUUM, and integrity checks
├── SimpleTicketSystem.Api/              -- Main API + MCP Server
│   ├── Controllers/                      -- REST API controllers
│   │   └── TicketsController.cs
│   ├── McpTools/                         -- MCP tool implementations (with abstraction layer)
│   │   └── TicketMcpTool.cs, IMcpAbstraction.cs
│   ├── Services/                         -- Business logic layer
│   │   └── ITicketService.cs, TicketService.cs
│   ├── Data/                             -- EF Core DbContext and migrations
│   │   └── AppDbContext.cs               -- Includes StepType discriminator configuration + null/empty step handling
│   ├── Models/                           -- Domain entities and DTOs
│   │   ├── Entities/Ticket.cs, Step.cs, TicketDependency.cs
│   │   └── Dtos/CreateTicketDto.cs, UpdateTicketDto.cs, SummaryTicketDto.cs, etc.
│   ├── appsettings.json                  -- Configuration file (includes status workflow)
│   └── Program.cs                        -- Startup configuration + runtime security check + MCP routing isolation
├── SimpleTicketSystem.Frontend/         -- Blazor WASM application
│   ├── Pages/                            -- Razor pages/components
│   │   ├── Overview.razor                -- Shows ticket table with dependency indicators + empty state
│   │   ├── NewTicket.razor               -- Includes dropdown for selecting dependencies
│   │   └── EditTicket.razor              -- Route: /tickets/{id}/edit (explicitly defined in App.razor)
│   ├── Services/                         -- API client service + AppState for state management
│   │   ├── TicketApiClient.cs            -- Includes error handling with toast notifications
│   │   └── AppStateService.cs            -- Preserve filter/search state via URL query params; router parses on initial load
│   ├── Routes/                           -- Route definitions including EditTicket route
│   │   └── App.razor                     -- Explicitly defines /tickets/{id}/edit route with query param parsing
│   └── Program.cs                        -- Blazor startup with router config for deep linking and initial URL state via NavigationManager
├── SimpleTicketSystem.ServiceDefaults/  -- Shared NuGet package
│   ├── RetryPolicyExtensions.cs          -- EF Core retry policy for transient errors
│   └── (Logging, metrics, health checks)
```

---

## 14. Error Handling Strategy

All error responses use Microsoft's `ProblemDetails` (RFC 7807) for consistent, machine-readable error structure:

| Scenario | HTTP Status Code | Response Body Format |
|----------|------------------|----------------------|
| Ticket not found (GET/PUT/DELETE) | 404 Not Found | ProblemDetails with `detail` field |
| Invalid input data (POST/PUT) | 400 Bad Request | ProblemDetails with `errors` dictionary for field-level validation errors |
| Invalid status transition | 400 Bad Request | ProblemDetails with descriptive error explaining why transition is invalid |
| Circular dependency detected | 400 Bad Request | ProblemDetails with clear message about circular reference |
| Server error (unexpected exception) | 500 Internal Server Error | ProblemDetails with generic error message |
| Successful DELETE | 204 No Content | Empty body |

Example ProblemDetails response for invalid status transition:
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "Cannot transition ticket from 'Completed' to 'Draft'. Valid transitions: Completed → (none). Ticket is in final state."
}
```

**MCP Error Mapping:**
All MCP tool errors are structured to map cleanly to ProblemDetails format. This ensures AI agents can reliably parse failure reasons and respond appropriately. Error responses include:
- `type`: URI identifying the error type
- `title`: Short human-readable summary
- `status`: HTTP status code
- `detail`: Detailed explanation of what went wrong
- `errors` (optional): Field-level validation errors as dictionary

**Frontend Error Handling:**
- Blazor WASM frontend includes a global error boundary and toast notification system
- API errors are caught by the HTTP client interceptor and displayed as toast notifications
- Network failures show user-friendly messages ("Unable to connect to server. Please try again.")
- Empty states in Overview table display helpful guidance for new users

---

## 15. Scalability & Performance Notes

### Current Design (Simple, Single Instance)
- SQLite with WAL mode is suitable for low-to-moderate concurrent access (< 100 users)
- No built-in redundancy or failover mechanisms
- Suitable for single-server deployment on-premises
- EF Core retry policy handles transient "database locked" errors gracefully

### State Synchronization Consideration
With AI agents modifying tickets via MCP and humans viewing them via Blazor, the frontend will show stale data until refreshed. For a simple system, manual refresh or periodic polling is acceptable. If real-time updates become necessary later, consider integrating SignalR to push changes from the API to connected Blazor clients automatically.

### Future Scaling Considerations
- If concurrent user count grows significantly:
  - Migrate from SQLite to PostgreSQL/SQL Server
  - Add connection pooling and caching layers
  - Consider read replicas for query-heavy workloads
- MCP server can be scaled independently if AI agent load is high
- **Dependency Querying:** The junction table (`TicketDependencies`) enables efficient SQL joins for dependency graph traversal. This avoids the full-table scans required by comma-separated string storage, making it suitable for AI agents that frequently query dependency relationships.

---

## 16. Open Questions / Assumptions

1. **Ticket ID Type:** Using integer auto-increment for simplicity; could use GUIDs if distributed systems are needed later
2. **Step Storage:** Implementation and Validation steps stored in same table with a `StepType` discriminator column. EF Core configuration handles automatic splitting into separate collections on the domain model, including graceful handling of null/empty step arrays. Step Content rejects both `null` AND empty strings (`""`).
3. **DependsOn Format:** Stored in junction table (`TicketDependencies`) for efficient querying via SQL joins. This enables fast dependency graph traversal without full-table scans.
4. **Status Transitions:** Defined in configuration file rather than hardcoded enums, allowing workflow changes without recompilation
5. **Delete Behavior:** Deleting a ticket with dependents will block deletion for safety
6. **PUT Semantics:** PUT endpoint accepts partial updates (not strict full-resource replacement) to simplify client implementation. Omitted fields are NOT nullified — they retain existing values. A dedicated PATCH endpoint may be added if REST compliance becomes necessary. This deviation is explicitly documented in API documentation and OpenAPI/Swagger specs.
7. **Edit Ticket Page Accessibility:** The Edit Ticket page is hidden from the side menu per requirements, but since there is no authentication, a user can still navigate directly to `/tickets/{id}/edit` by typing the URL. This is acceptable behavior for this system (no security boundary exists).
8. **SummaryTicket DTO:** Search results return summary data only to optimize payload size. Full ticket details with steps are available via `GET /api/tickets/{id}` or the `read_ticket` MCP tool when needed.
9. **Audit Timestamps:** `CreatedAt` and `UpdatedAt` fields track ticket lifecycle for debugging AI agent actions. These are automatically managed by EF Core value generators.
10. **MCP Routing Isolation:** The `/mcp` endpoint uses streamable HTTP transport which MUST be isolated from standard MVC routes to prevent routing conflicts. This is achieved via explicit middleware registration with route metadata.
11. **Search Scope:** The `search` parameter in `GET /api/tickets` searches both `Name` and `Description` fields using case-insensitive substring matching. Results include tickets where EITHER field contains the search term.
12. **Filtering Logic:** All filtering (status, search) is applied server-side via query parameters for performance as data grows. Client-side filtering is NOT used.
13. **Step Validation Layers:** Step Content validation (`null` and empty string rejection) occurs at BOTH the API boundary (model binding / DTO validation) AND the Service Layer to catch invalid inputs from MCP tools that might bypass standard model binding.

---

*End of System Design Specification Draft v1.0*