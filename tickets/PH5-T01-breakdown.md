# Create appsettings.json Structure

## Ticket ID
PH5-T01

## Ticket Title
Create appsettings.json Configuration Structure with ConnectionStrings, CORS, TicketWorkflow, and Backup Sections

## Description & Scope

Populate `SimpleTicketSystem.Api/appsettings.json` with the complete configuration structure required by the system design specification (SDS section 10.3). This includes adding the SQLite connection string with WAL mode parameters, CORS policy settings, ticket status workflow definitions (default status, valid statuses, and allowed transitions), and backup service configuration (interval, retention, directory path, VACUUM schedule, integrity check toggle).

**In Scope:**
- Add `ConnectionStrings:DefaultConnection` key with SQLite connection string including WAL mode parameters
- Add `CORS` section with origin policy settings
- Add `TicketWorkflow` section with DefaultStatus, ValidStatuses array, and Transitions array defining allowed status transitions
- Add `Backup` section with Enabled flag, IntervalMinutes, RetentionCount, BackupDirectory path, VacuumIntervalDays, and RunIntegrityCheck toggle
- Validate that the resulting JSON is syntactically correct and all keys match the expected configuration paths referenced by other components

**Out of Scope:**
- Creating strongly-typed configuration model classes (covered by PH5-T02)
- Registering configuration in DI container via `IOptions<T>` (covered by PH5-T03)
- Modifying Program.cs to read or consume these config values (covered by later tickets)

## Implementation Steps

### Phase 1: Add ConnectionStrings Section

- Step 1. Open `SimpleTicketSystem.Api/appsettings.json` and add a top-level `"ConnectionStrings"` object containing the key `"DefaultConnection"` with the value `"Data Source=AppData/tickets.db;Mode=ReadWrite;Cache=Shared;Journal Mode=WAL"`. Place this section at the top of the file before the existing `"Logging"` section for readability.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Add CORS Configuration Section

- Step 2. In `SimpleTicketSystem.Api/appsettings.json`, add a top-level `"CORS"` object containing the key `"AllowAllOrigins"` with the boolean value `true`. Place this section after `"AllowedHosts"`. This configures the default CORS policy to allow all origins, matching the SDS requirement that no authentication means no security boundary to enforce.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Add TicketWorkflow Configuration Section

- Step 3. In `SimpleTicketSystem.Api/appsettings.json`, add a top-level `"TicketWorkflow"` object with the following structure:
  - `"DefaultStatus": "Draft"` — sets the default status for newly created tickets
  - `"ValidStatuses": ["Draft", "Ready", "InProgress", "Completed"]` — defines all valid status values that can be assigned to a ticket
  - `"Transitions"` — an array of allowed status transitions, each with `"From"` and `"To"` properties:
    - `{"From": "Draft", "To": "Ready"}`
    - `{"From": "Ready", "To": "InProgress"}`
    - `{"From": "InProgress", "To": "Completed"}`

  This section defines the config-driven status workflow as specified in SDS section 11.1, allowing status transitions to be modified without recompilation. Place this section after `"CORS"`.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Add Backup Configuration Section

- Step 4. In `SimpleTicketSystem.Api/appsettings.json`, add a top-level `"Backup"` object with the following structure:
  - `"Enabled": true` — enables/disables the backup service
  - `"IntervalMinutes": 30` — interval between backups in minutes (default: 30)
  - `"RetentionCount": 5` — number of recent backups to retain (default: 5)
  - `"BackupDirectory": "AppData/Backups"` — relative path where backup files are stored
  - `"VacuumIntervalDays": 1` — interval in days between VACUUM maintenance runs (default: daily)
  - `"RunIntegrityCheck": true` — enables PRAGMA integrity_check during each backup cycle

  Place this section after `"TicketWorkflow"`. This matches the SDS section 8.3 automated backup service configuration requirements.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Validate JSON Syntax and Structure

- Step 5. After all sections are added, verify that `SimpleTicketSystem.Api/appsettings.json` is valid JSON by running `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`. ASP.NET Core will parse appsettings.json at startup; invalid JSON will cause a build or runtime failure. Additionally, manually inspect the file to confirm all required keys are present:
  - `ConnectionStrings:DefaultConnection` — contains WAL mode parameters
  - `CORS:AllowAllOrigins` — boolean true
  - `TicketWorkflow:DefaultStatus`, `TicketWorkflow:ValidStatuses`, `TicketWorkflow:Transitions` — status workflow definitions
  - `Backup:Enabled`, `Backup:IntervalMinutes`, `Backup:RetentionCount`, `Backup:BackupDirectory`, `Backup:VacuumIntervalDays`, `Backup:RunIntegrityCheck` — backup service settings

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/appsettings.json` and confirm it contains all required sections: ConnectionStrings with DefaultConnection (including WAL mode), CORS with AllowAllOrigins, TicketWorkflow with DefaultStatus/ValidStatuses/Transitions, and Backup with Enabled/IntervalMinutes/RetentionCount/BackupDirectory/VacuumIntervalDays/RunIntegrityCheck.
- Verification Step 2. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors (valid JSON is required for the project to build).
- Verification Step 3. Verify that the connection string value `"Data Source=AppData/tickets.db;Mode=ReadWrite;Cache=Shared;Journal Mode=WAL"` matches exactly the format specified in SDS section 8.1.
- Verification Step 4. Validate JSON syntax using an online JSON validator or by running `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirming the application starts without configuration parsing errors.

## Depends On
PH4-T08 (Configure DbContext Registration in Program.cs — DbContext registration reads the connection string from config, so the key must exist before the app can start successfully)

## References
- [Microsoft Learn - Configuration in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/) — Documentation for configuration sources including JSON files and how to bind settings.
- [System Design Specification - Section 10.3: Configuration Management](system_design_specification.md#configuration-management) — Defines the expected appsettings.json structure with all sections (ConnectionStrings, CORS, TicketWorkflow, Backup).
- [System Design Specification - Section 8.1: Database Technology](system_design_specification.md#database-technology) — Specifies SQLite connection string format including WAL mode parameters (`Data Source=AppData/tickets.db;Mode=ReadWrite;Cache=Shared;Journal Mode=WAL`).
- [System Design Specification - Section 11.1: Ticket Status Transitions](system_design_specification.md#ticket-status-transitions) — Defines the status workflow (Draft → Ready → InProgress → Completed) that must be externalized to config.
- Consideration: The connection string uses a relative path (`AppData/tickets.db`). This resolves relative to the application's working directory, which may differ depending on how the app is launched (e.g., `dotnet run` vs published binary). Ensure the AppData directory is created at startup as done in PH4-T08.
- Consideration: The TicketWorkflow configuration allows status values and transitions to be changed without recompilation. However, changing these values requires a full application restart — they are not hot-reloadable unless explicitly implemented with `IOptionsMonitor<T>`.
- Evaluation: Storing all configuration in appsettings.json (rather than environment variables or separate files) keeps the system simple and self-contained for on-premises deployment. Environment variable overrides can still be used at runtime via ASP.NET Core's built-in configuration provider hierarchy.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, JSON Configuration, SQLite
