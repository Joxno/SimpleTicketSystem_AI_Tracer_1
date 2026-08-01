# Create BackupService Class Structure

## Ticket ID
PH10-T01

## Ticket Title
Create `IBackupService` Interface and `BackupService` Implementation as an `IHostedService` in the AppHost Project

## Description & Scope

Define the foundational structure for the automated SQLite backup background service. This includes creating the `IBackupService` interface and a concrete `BackupService` class that implements `IHostedService`, providing the `StartAsync`/`StopAsync` lifecycle required by ASP.NET Core's hosted service infrastructure. The BackupService will reside in the `SimpleTicketSystem.AppHost` project as specified by the system design specification (SDS section 8.3).

This ticket establishes only the class skeleton and interface — no backup logic, timer, file copy, or maintenance features are implemented yet. Those follow in subsequent tickets (PH10-T02 through PH10-T07). The service must be structured to read configuration from `IOptions<BackupConfig>` which was already defined in PH5-T02 and registered in PH5-T03.

**In Scope:**
- Create `IBackupService` interface in the AppHost project defining the contract for backup operations
- Create `BackupService` class implementing both `IBackupService` and `IHostedService`
- Implement placeholder `StartAsync`/`StopAsync` methods that satisfy the `IHostedService` lifecycle (logging-only, no functional backup logic yet)
- Add DI dependency for `IOptions<BackupConfig>` to enable configuration-driven behavior in later tickets

**Out of Scope:**
- Periodic timer implementation (PH10-T02)
- File copy logic for DB + WAL + SHM (PH10-T03)
- Rolling retention policy (PH10-T04)
- Cross-platform path handling details (PH10-T05)
- SQLite VACUUM command (PH10-T06)
- PRAGMA integrity_check (PH10-T07)
- DI registration in Program.cs (PH10-T08)

## Implementation Steps

### Phase 1: Create IBackupService Interface

- Step 1. Create a new file `SimpleTicketSystem.AppHost/Services/IBackupService.cs`. Define the interface that specifies the contract for backup operations. The interface should declare methods for performing a single backup cycle and any other operations needed by the service lifecycle. Use this structure:

```csharp
namespace SimpleTicketSystem.AppHost.Services;

/// <summary>
/// Contract for the automated SQLite backup background service.
/// </summary>
public interface IBackupService
{
    /// <summary>
    /// Performs a single backup cycle, including file copy and optional maintenance tasks.
    /// </summary>
    Task PerformBackupAsync(CancellationToken cancellationToken = default);
}
```

Place the interface in a `Services` namespace subfolder within the AppHost project to keep it organized alongside other service implementations. The `PerformBackupAsync` method will be implemented in subsequent tickets (PH10-T02 through PH10-T07) with actual backup logic.

- Relevant Skills: csharp-code-style, dotnet-library-guidelines

### Phase 2: Create BackupService Class Skeleton

- Step 2. Create a new file `SimpleTicketSystem.AppHost/Services/BackupService.cs`. Define the `BackupService` class that implements both `IBackupService` and `IHostedService`. The class must accept an `ILogger<BackupService>` for structured logging and `IOptions<BackupConfig>` for configuration access via constructor injection. Use this skeleton:

```csharp
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SimpleTicketSystem.AppHost.Services;

/// <summary>
/// Background hosted service that performs periodic SQLite database backups with VACUUM maintenance and integrity checks.
/// </summary>
public class BackupService : IBackupService, IHostedService, IDisposable
{
    private readonly ILogger<BackupService> _logger;
    private readonly IOptions<BackupConfig> _config;

    public BackupService(ILogger<BackupService> logger, IOptions<BackupConfig> config)
    {
        _logger = logger;
        _config = config;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting backup service...");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping backup service...");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task PerformBackupAsync(CancellationToken cancellationToken = default)
    {
        // Placeholder: backup logic to be implemented in subsequent tickets
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        // No resources to dispose at this stage
    }
}
```

The `StartAsync` and `StopAsync` methods are required by the `IHostedService` interface. At this stage they only log informational messages — the actual timer initialization will be added in PH10-T02. The `PerformBackupAsync` method is a placeholder that will be fleshed out across tickets PH10-T03 through PH10-T07 with file copy, VACUUM, and integrity check logic.

- Relevant Skills: csharp-code-style, dotnet-library-guidelines

### Phase 3: Add Required Using Directives for BackupConfig

- Step 3. Ensure that `SimpleTicketSystem.AppHost/Services/BackupService.cs` can reference the `BackupConfig` type defined in the API project. Since `BackupConfig` lives in `SimpleTicketSystem.Api/Config/BackupConfig.cs`, you have two options:
  - **Option A (Preferred):** Add a `<ProjectReference>` from AppHost to the Api project if one does not already exist, allowing direct access to `BackupConfig`. Check `SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` for an existing reference.
  - **Option B:** If adding a cross-project reference is undesirable (to avoid circular dependencies), duplicate the `BackupConfig` class definition locally in the AppHost project under `SimpleTicketSystem.AppHost/Config/BackupConfig.cs`.

Verify which approach works by attempting to compile after Step 4. The `<ProjectReference>` already exists implicitly since Aspire generates `Projects.*` metadata classes automatically, but this does not expose non-metadata types from the Api project. If compilation fails due to missing `BackupConfig`, use Option B (local copy in AppHost).

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 4: Build Solution to Confirm Compilation

- Step 4. Build the entire solution to verify that the new interface and service class compile correctly with all dependencies resolved:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that `IBackupService` and `BackupService` are syntactically correct, the `IHostedService` interface is available, and the `BackupConfig` type reference resolves properly.

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.AppHost/Services/IBackupService.cs` and confirm it defines a public interface with a `Task PerformBackupAsync(CancellationToken)` method.
- Verification Step 2. Inspect `SimpleTicketSystem.AppHost/Services/BackupService.cs` and confirm it implements both `IBackupService` and `IHostedService`, with constructor injection for `ILogger<BackupService>` and `IOptions<BackupConfig>`.
- Verification Step 3. Confirm that `StartAsync` and `StopAsync` methods are present in BackupService, returning `Task.CompletedTask` with a log message (no functional backup logic yet).
- Verification Step 4. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

## Depends On
PH9-T04 (Enable Aspire Dashboard Integration — the AppHost project must be fully configured with telemetry before adding new hosted services)

## References
- [Microsoft Learn - Background tasks with hosted services](https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services) — Documentation for implementing `IHostedService` including lifecycle methods, cancellation tokens, and disposal patterns.
- [System Design Specification - Section 8.3: Backup Strategy & Automation](system_design_specification.md#backup-strategy--automation) — Defines the backup service requirements including file copy (DB + WAL + SHM), rolling retention, VACUUM maintenance, PRAGMA integrity_check, and cross-platform path handling.
- [System Design Specification - Section 10.3: Configuration Management](system_design_specification.md#configuration-management) — Defines the Backup configuration section in appsettings.json that this service will consume via `IOptions<BackupConfig>`.
- Consideration: The BackupService is placed in the AppHost project (not Api), as specified by the SDS architecture diagram. This means it runs alongside the orchestrator and has direct access to the SQLite database file path on disk, rather than needing to reach into another process.
- Evaluation: Using `IHostedService` over `BackgroundService` provides more control over the startup/shutdown lifecycle. The BackupService implements `IHostedService` directly so that it can manage a `PeriodicTimer` with proper disposal in `StopAsync`, rather than relying on `BackgroundService.ExecuteAsync` which has limited cancellation semantics for periodic operations.

## Technology
C#, .NET 10, ASP.NET Core IHostedService, SQLite, Azure Aspire, Microsoft.Extensions.Options, OpenTelemetry Logging
