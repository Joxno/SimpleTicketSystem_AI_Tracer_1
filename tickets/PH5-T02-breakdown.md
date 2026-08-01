# Create Configuration Model Classes for Options Pattern Binding

## Ticket ID
PH5-T02

## Ticket Title
Create Strongly-Typed Configuration Model Classes (`TicketWorkflowConfig` and `BackupConfig`) for ASP.NET Core Options Pattern Binding

## Description & Scope

Define C# configuration model classes that map to the JSON structure created in PH5-T01, enabling strongly-typed access via the ASP.NET Core `IOptions<T>` pattern. Two main config classes are required: `TicketWorkflowConfig` (for status workflow settings) and `BackupConfig` (for backup service settings). Each class must have public read-write properties matching the JSON configuration keys exactly so that `builder.Services.Configure<T>()` can bind them automatically.

**In Scope:**
- Create `TicketWorkflowConfig` class with properties: DefaultStatus, ValidStatuses, Transitions (with nested TransitionRule class)
- Create `BackupConfig` class with properties: Enabled, IntervalMinutes, RetentionCount, BackupDirectory, VacuumIntervalDays, RunIntegrityCheck
- Ensure all classes follow C# naming conventions and use appropriate types matching the JSON structure
- Place config classes in a dedicated folder within the Api project for clean organization

**Out of Scope:**
- Registering configuration in DI container via `builder.Services.Configure<T>()` (covered by PH5-T03)
- Consuming config values in services or controllers (covered by later tickets)
- Modifying appsettings.json structure (covered by PH5-T01)

## Implementation Steps

### Phase 1: Create Configuration Directory Structure

- Step 1. Create a new directory `SimpleTicketSystem.Api/Config/` to hold all strongly-typed configuration model classes, following Clean Architecture separation of concerns. Run the command `mkdir SimpleTicketSystem.Api\Config` on Windows PowerShell.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Create TransitionRule Nested Config Class

- Step 2. Create a new file `SimpleTicketSystem.Api/Config/TransitionRule.cs`. Define a public class `TransitionRule` with two properties: `From` (type `string`) and `To` (type `string`). These represent an allowed status transition pair from the TicketWorkflow configuration. Use auto-properties with `{ get; set; }` syntax for binding compatibility.

```csharp
namespace SimpleTicketSystem.Api.Config;

public class TransitionRule
{
    public string? From { get; set; }
    public string? To { get; set; }
}
```

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Create TicketWorkflowConfig Class

- Step 3. Create a new file `SimpleTicketSystem.Api/Config/TicketWorkflowConfig.cs`. Define a public class `TicketWorkflowConfig` with the following properties matching the JSON structure from SDS section 10.3:
  - `DefaultStatus` — type `string?`, maps to `"DefaultStatus"` in config (default status for new tickets)
  - `ValidStatuses` — type `List<string>?`, maps to `"ValidStatuses"` array in config (all valid status values)
  - `Transitions` — type `List<TransitionRule>?`, maps to `"Transitions"` array in config (allowed transition pairs)

```csharp
namespace SimpleTicketSystem.Api.Config;

public class TicketWorkflowConfig
{
    public string? DefaultStatus { get; set; }
    public List<string>? ValidStatuses { get; set; }
    public List<TransitionRule>? Transitions { get; set; }
}
```

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Create BackupConfig Class

- Step 4. Create a new file `SimpleTicketSystem.Api/Config/BackupConfig.cs`. Define a public class `BackupConfig` with the following properties matching the JSON structure from SDS section 10.3:
  - `Enabled` — type `bool`, maps to `"Enabled"` in config (enable/disable backup service)
  - `IntervalMinutes` — type `int`, maps to `"IntervalMinutes"` in config (backup interval in minutes)
  - `RetentionCount` — type `int`, maps to `"RetentionCount"` in config (number of backups to retain)
  - `BackupDirectory` — type `string?`, maps to `"BackupDirectory"` in config (path for backup files)
  - `VacuumIntervalDays` — type `int`, maps to `"VacuumIntervalDays"` in config (VACUUM maintenance interval)
  - `RunIntegrityCheck` — type `bool`, maps to `"RunIntegrityCheck"` in config (enable PRAGMA integrity_check)

```csharp
namespace SimpleTicketSystem.Api.Config;

public class BackupConfig
{
    public bool Enabled { get; set; }
    public int IntervalMinutes { get; set; }
    public int RetentionCount { get; set; }
    public string? BackupDirectory { get; set; }
    public int VacuumIntervalDays { get; set; }
    public bool RunIntegrityCheck { get; set; }
}
```

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Verify Compilation and Options Pattern Compatibility

- Step 5. Build the Api project to confirm all configuration classes compile without errors. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and verify zero compilation errors. Inspect each config class file to ensure:
  - All properties are public with `{ get; set; }` (required for ASP.NET Core configuration binding)
  - Property names match the JSON keys in `appsettings.json` using case-insensitive matching (ASP.NET Core handles this automatically)
  - The classes are non-abstract with implicit parameterless constructors (required by the Options pattern per Microsoft documentation)
  - Collection properties use `List<T>` types that match the JSON array structure

- Relevant Skills: csharp-code-style, setup-dotnet-project, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Config/TicketWorkflowConfig.cs` and confirm it has properties: DefaultStatus (string?), ValidStatuses (List<string>?), Transitions (List<TransitionRule>?).
- Verification Step 3. Inspect `SimpleTicketSystem.Api/Config/BackupConfig.cs` and confirm it has properties: Enabled (bool), IntervalMinutes (int), RetentionCount (int), BackupDirectory (string?), VacuumIntervalDays (int), RunIntegrityCheck (bool).
- Verification Step 4. Inspect `SimpleTicketSystem.Api/Config/TransitionRule.cs` and confirm it has properties: From (string?), To (string?).
- Verification Step 5. Verify that all config classes are non-abstract, have public read-write auto-properties, and use the `SimpleTicketSystem.Api.Config` namespace — these are requirements for ASP.NET Core Options pattern binding via `IOptions<T>`.

## Depends On
PH5-T01 (Create appsettings.json Structure — the JSON configuration must exist first so that the config model classes have a matching structure to bind against)

## References
- [Microsoft Learn - Options pattern in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options?view=aspnetcore-10.0) — Documentation for the Options pattern, including requirements: non-abstract class with public parameterless constructor and public read-write properties.
- [Microsoft Learn - App configuration](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/) — Documentation for configuration sources, binding, and strongly-typed options in ASP.NET Core.
- [System Design Specification - Section 10.3: Configuration Management](system_design_specification.md#configuration-management) — Defines the expected appsettings.json structure that these config classes must map to (TicketWorkflow and Backup sections).
- [System Design Specification - Section 11.1: Ticket Status Transitions](system_design_specification.md#ticket-status-transitions) — Defines the status workflow configuration shape (DefaultStatus, ValidStatuses, Transitions with From/To pairs).
- Consideration: Configuration property names must match JSON keys using case-insensitive convention. ASP.NET Core's `Configure<T>()` handles this automatically, but manual inspection is recommended to avoid subtle binding failures.
- Consideration: The config classes use nullable reference types (`string?`) for optional fields. This is important because the Options pattern will bind null values from missing config keys rather than throwing exceptions. Boolean and int properties have default values (false/0) if the config key is absent.
- Evaluation: Using separate config classes per section (TicketWorkflowConfig, BackupConfig) follows the Options pattern best practice of encapsulation — each consumer only depends on the configuration it needs, not a monolithic settings object.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, IOptions<T> Pattern, Configuration Binding
