# Register BackupService in AppHost DI Container

## Ticket ID
PH10-T08

## Ticket Title
Register `BackupService` as an `IHostedService` in AppHost DI Container with Configuration Binding

## Description & Scope

Complete the final integration step for the automated SQLite backup service by registering it in the ASP.NET Core dependency injection container within the AppHost project. The BackupService class was fully implemented across PH10-T01 through PH10-T07, implementing `IHostedService` with timer-driven periodic backups, file copy logic (DB + WAL + SHM), rolling retention policy, cross-platform path handling, VACUUM maintenance, and PRAGMA integrity_check.

This ticket wires the service into the AppHost startup pipeline so that it begins executing automatically when the application starts. It also ensures that `IOptions<BackupConfig>` is properly bound from configuration so the service can read settings like backup interval, retention count, backup directory path, VACUUM schedule, and integrity check toggle at runtime.

**In Scope:**
- Add `builder.Services.AddHostedService<BackupService>()` to AppHost Program.cs for DI registration
- Ensure `IOptions<BackupConfig>` is bound from the `"Backup"` configuration section in appsettings.json via `Configure<T>()`
- Verify that BackupConfig type is accessible within the AppHost project (either via existing project reference or local copy)
- Build and verify the solution compiles cleanly

**Out of Scope:**
- Changes to BackupService implementation logic — all core functionality was completed in PH10-T01 through PH10-T07
- Creating new configuration keys — the `"Backup"` section already exists from PH5-T01
- Testing backup execution at runtime — that is covered by end-to-end testing in PH15-T06

## Implementation Steps

### Phase 1: Ensure BackupConfig Type Accessibility in AppHost Project

- Step 1. Check whether `SimpleTicketSystem.AppHost` has a project reference to `SimpleTicketSystem.Api` (which contains the `BackupConfig` class defined in `SimpleTicketSystem.Api/Config/BackupConfig.cs`). Inspect `SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` for an existing `<ProjectReference Include="..\SimpleTicketSystem.Api\SimpleTicketSystem.Api.csproj" />`. If present, the `BackupConfig` type is already accessible and you can proceed to Step 2.

- Relevant Skills: setup-dotnet-project, csharp-code-style

- Step 2. If no project reference exists from AppHost to Api (and compilation fails due to missing `BackupConfig`), create a local copy of the BackupConfig class in the AppHost project. Create a new file `SimpleTicketSystem.AppHost/Config/BackupConfig.cs` with the following content matching the structure defined in PH5-T02:

```csharp
namespace SimpleTicketSystem.AppHost.Config;

/// <summary>
/// Configuration model for the automated SQLite backup service settings.
/// </summary>
public class BackupConfig
{
    /// <summary>
    /// Enables or disables the backup service.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Interval between backups in minutes (default: 30).
    /// </summary>
    public int IntervalMinutes { get; set; } = 30;

    /// <summary>
    /// Number of recent backups to retain (default: 5).
    /// </summary>
    public int RetentionCount { get; set; } = 5;

    /// <summary>
    /// Relative or absolute path where backup files are stored.
    /// </summary>
    public string? BackupDirectory { get; set; } = "AppData/Backups";

    /// <summary>
    /// Interval in days between VACUUM maintenance runs (default: 1).
    /// </summary>
    public int VacuumIntervalDays { get; set; } = 1;

    /// <summary>
    /// Enables PRAGMA integrity_check during each backup cycle.
    /// </summary>
    public bool RunIntegrityCheck { get; set; } = true;
}
```

This local copy avoids introducing a cross-project dependency from AppHost to Api, which is undesirable since the AppHost orchestrates multiple projects and should remain lightweight. The property names and types must match exactly with those in `SimpleTicketSystem.Api/Config/BackupConfig.cs` so that they bind correctly to the same `"Backup"` JSON section in appsettings.json.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 2: Add Configuration Binding for BackupConfig in AppHost Program.cs

- Step 3. In `SimpleTicketSystem.AppHost/Program.cs`, add a configuration registration call that binds the `"Backup"` JSON section from appsettings.json to the `BackupConfig` class using the Options pattern. Place this line after any existing service registrations but before the `t_Builder.Build()` call:

```csharp
t_Builder.Services.Configure<BackupConfig>(t_Builder.Configuration.GetSection("Backup"));
```

This enables the BackupService constructor (which requires `IOptions<BackupConfig>`) to receive its configuration values at runtime. The section name `"Backup"` must match the top-level key in appsettings.json exactly. Once registered, any service can inject `IOptions<BackupConfig>` to access backup settings like `Enabled`, `IntervalMinutes`, `RetentionCount`, etc.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Register BackupService as a Hosted Service in AppHost Program.cs

- Step 4. In `SimpleTicketSystem.AppHost/Program.cs`, add the hosted service registration for BackupService immediately after the configuration binding (Step 3). Add this line:

```csharp
t_Builder.Services.AddHostedService<BackupService>();
```

This registers `BackupService` as an `IHostedService` in the DI container. ASP.NET Core will automatically call `StartAsync` when the application starts and `StopAsync` when it shuts down. The BackupService constructor requires `ILogger<BackupService>` (provided by default) and `IOptions<BackupConfig>` (registered in Step 3), so no additional service registration is needed.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Add Required Using Directive for BackupService in Program.cs

- Step 5. Ensure that the `using` directive for the BackupService namespace is present at the top of `SimpleTicketSystem.AppHost/Program.cs`. Check whether a using statement like `using SimpleTicketSystem.AppHost.Services;` already exists. If not, add it near the top of the file alongside other project-level usings:

```csharp
using SimpleTicketSystem.AppHost.Services;
```

This import is required so that the type name `BackupService` resolves in the generic `AddHostedService<BackupService>()` call without needing a fully qualified namespace prefix. Also ensure that if you created a local `BackupConfig` copy (Step 2), its namespace (`SimpleTicketSystem.AppHost.Config`) is also imported or that the generic `Configure<BackupConfig>()` call uses the fully qualified type name.

- Relevant Skills: csharp-code-style

### Phase 5: Build and Verify Compilation

- Step 6. Build the entire solution to confirm that all changes compile without errors:

```bash
dotnet build SimpleTicketSystem.sln
```

The build must succeed with zero compilation errors across all projects. This confirms that BackupService is properly registered, configuration binding resolves correctly, and the DI container can construct the service at runtime.

- Relevant Skills: csharp-code-style, setup-dotnet-project

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.AppHost/Program.cs` and confirm it contains `t_Builder.Services.Configure<BackupConfig>(t_Builder.Configuration.GetSection("Backup"))` placed before `Build()`.
- Verification Step 2. Confirm that Program.cs also contains `t_Builder.Services.AddHostedService<BackupService>()` placed after the configuration binding line.
- Verification Step 3. Verify that a using directive for `SimpleTicketSystem.AppHost.Services` (or equivalent) is present at the top of Program.cs so that `BackupService` resolves without qualification.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.
- Verification Step 5. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and check the console output for the log message `"Starting backup service..."` from BackupService's `StartAsync` method, confirming the service initialized successfully.

## Depends On
PH10-T07 (Implement PRAGMA integrity_check — the final implementation step of BackupService; all core methods including `PerformBackupAsync`, `RunIntegrityCheckAsync`, `ExecuteVacuumAsync`, timer logic, file copy, and retention policy must be complete before registration)

## References
- [Microsoft Learn - Background tasks with hosted services](https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services) — Documentation for implementing `IHostedService` including lifecycle methods, cancellation tokens, and DI registration patterns.
- [Microsoft Learn - IOptions pattern in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options) — Options pattern for strongly-typed configuration binding using `Configure<T>()`.
- [System Design Specification - Section 8.3: Backup Strategy & Automation](system_design_specification.md#backup-strategy--automation) — Defines the backup service requirements including file copy, rolling retention, VACUUM maintenance, PRAGMA integrity_check, and cross-platform path handling.
- Consideration: The `BackupConfig` class is duplicated locally in AppHost rather than adding a project reference from AppHost to Api. This avoids circular dependency risks since AppHost orchestrates multiple projects including Api. Both config classes share the same property structure so they bind to the same `"Backup"` JSON section independently.
- Evaluation: Using `AddHostedService<T>()` over manual `IHostedService` registration because it is the standard ASP.NET Core pattern for background services, providing automatic lifecycle management (StartAsync on startup, StopAsync on shutdown) with proper cancellation token propagation.

## Technology
C#, .NET 10, ASP.NET Core Hosted Service, Azure Aspire, Dependency Injection, IOptions Pattern, SQLite
