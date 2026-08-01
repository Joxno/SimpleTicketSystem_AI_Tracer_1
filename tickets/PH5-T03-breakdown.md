# Register Configuration in Program.cs for Options Pattern Binding

## Ticket ID
PH5-T03

## Ticket Title
Register Strongly-Typed Configuration (`TicketWorkflowConfig` and `BackupConfig`) in `Program.cs` Using ASP.NET Core `IOptions<T>` Pattern

## Description & Scope

Add configuration registration calls to `SimpleTicketSystem.Api/Program.cs` that bind the JSON sections from `appsettings.json` (created in PH5-T01) to the strongly-typed config model classes (created in PH5-T02). This enables runtime access to workflow and backup settings via dependency injection using `IOptions<TicketWorkflowConfig>` and `IOptions<BackupConfig>`.

**In Scope:**
- Add `using` directive for the Config namespace in Program.cs
- Register `TicketWorkflowConfig` bound to the `"TicketWorkflow"` config section using `builder.Services.Configure<TicketWorkflowConfig>()`
- Register `BackupConfig` bound to the `"Backup"` config section using `builder.Services.Configure<BackupConfig>()`
- Place registration calls after service defaults but before `Build()` call in Program.cs
- Verify that configuration values are accessible at runtime via DI injection

**Out of Scope:**
- Creating config model classes (covered by PH5-T02)
- Creating appsettings.json structure (covered by PH5-T01)
- Consuming config values in services or controllers (covered by later tickets like PH6-T09 for status transitions)
- Adding `IOptionsMonitor<T>` for hot-reloadable configuration (not required; config is read at startup only per SDS design)

## Implementation Steps

### Phase 1: Add Using Directive for Config Namespace

- Step 1. Add the using directive `using SimpleTicketSystem.Api.Config;` to the top of `SimpleTicketSystem.Api/Program.cs`. This import is required so that `TicketWorkflowConfig` and `BackupConfig` type names are resolvable in the generic `Configure<T>()` calls without fully qualified namespace prefixes. Place this using after any existing global usings but before the `WebApplication.CreateBuilder(args)` call on line 1.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 2: Register TicketWorkflowConfig with Options Pattern

- Step 2. In `SimpleTicketSystem.Api/Program.cs`, add the configuration registration call for the ticket status workflow settings immediately after the existing service registrations (after line 4 `t_Builder.Services.AddOpenApi();` and before line 6 `var t_App = t_Builder.Build();`). Add this line:

```csharp
t_Builder.Services.Configure<TicketWorkflowConfig>(t_Builder.Configuration.GetSection("TicketWorkflow"));
```

This binds the `"TicketWorkflow"` JSON section from `appsettings.json` to the `TicketWorkflowConfig` class. The section name `"TicketWorkflow"` must match the top-level key in appsettings.json exactly (case-insensitive by default). Once registered, any service can inject `IOptions<TicketWorkflowConfig>` to access `DefaultStatus`, `ValidStatuses`, and `Transitions` at runtime.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 3: Register BackupConfig with Options Pattern

- Step 3. In `SimpleTicketSystem.Api/Program.cs`, add the configuration registration call for the backup service settings immediately after the TicketWorkflowConfig registration (Step 2). Add this line:

```csharp
t_Builder.Services.Configure<BackupConfig>(t_Builder.Configuration.GetSection("Backup"));
```

This binds the `"Backup"` JSON section from `appsettings.json` to the `BackupConfig` class. The section name `"Backup"` must match the top-level key in appsettings.json exactly (case-insensitive by default). Once registered, any service can inject `IOptions<BackupConfig>` to access backup settings like `Enabled`, `IntervalMinutes`, `RetentionCount`, etc. at runtime.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Verify Program.cs Structure and Build

- Step 4. After adding the configuration registrations, verify that `SimpleTicketSystem.Api/Program.cs` has the correct structure with services registered before `Build()`. The file should follow this order:
  1. Using directives (including the new `using SimpleTicketSystem.Api.Config;`)
  2. `WebApplication.CreateBuilder(args)` call
  3. Service registrations (`AddOpenApi`, `Configure<TicketWorkflowConfig>`, `Configure<BackupConfig>`)
  4. `Build()` call
  5. HTTP pipeline configuration and `Run()`

  Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors. The build will fail if the config classes from PH5-T02 are missing or if the using directive is incorrect, so this step validates the end-to-end integration of all three Phase-5 tickets (PH5-T01 appsettings.json, PH5-T02 config classes, PH5-T03 registration).

- Relevant Skills: csharp-code-style, setup-dotnet-project, best-practices-dotnet-web-api

### Phase 5: Verify Runtime Configuration Access

- Step 5. Start the API application using `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and verify that it starts without configuration binding errors. ASP.NET Core's Options pattern will throw at registration time if the config section is missing or cannot be bound to the target type. A successful startup confirms that:
  - The `"TicketWorkflow"` section in appsettings.json maps correctly to `TicketWorkflowConfig` properties
  - The `"Backup"` section in appsettings.json maps correctly to `BackupConfig` properties
  - All property types are compatible (e.g., JSON arrays map to `List<T>`, booleans map to `bool`, integers map to `int`)

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Api/Program.cs` and confirm it contains the using directive `using SimpleTicketSystem.Api.Config;`.
- Verification Step 2. Inspect `SimpleTicketSystem.Api/Program.cs` and confirm it contains `t_Builder.Services.Configure<TicketWorkflowConfig>(t_Builder.Configuration.GetSection("TicketWorkflow"))` placed before `Build()`.
- Verification Step 3. Inspect `SimpleTicketSystem.Api/Program.cs` and confirm it contains `t_Builder.Services.Configure<BackupConfig>(t_Builder.Configuration.GetSection("Backup"))` placed before `Build()`.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 5. Run `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and verify the application starts without configuration binding exceptions (no startup crash related to missing config sections or type mismatches).

## Depends On
PH5-T01 (Create appsettings.json Structure — the JSON config sections must exist for `GetSection()` to find them), PH5-T02 (Create Configuration Model Classes — the target types `TicketWorkflowConfig` and `BackupConfig` must be compiled before they can be used in generic `Configure<T>()` calls)

## References
- [Microsoft Learn - Options pattern in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/options?view=aspnetcore-10.0) — Documentation for the Options pattern, including `IOptions<T>`, section binding with `GetSection()`, and requirements on config classes (non-abstract, public read-write properties).
- [Microsoft Learn - App configuration](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/) — Documentation for configuration sources, hierarchical key paths, and how `GetSection()` maps JSON sections to strongly-typed objects.
- [System Design Specification - Section 10.3: Configuration Management](system_design_specification.md#configuration-management) — Defines the appsettings.json structure with TicketWorkflow and Backup sections that this ticket binds to.
- Consideration: The Options pattern uses `IOptions<T>` which caches the configuration at startup. Changes to appsettings.json after the application starts will NOT be reflected unless `IOptionsMonitor<T>` is used instead. For this system, startup-time binding is sufficient since status workflow and backup settings are not expected to change dynamically.
- Consideration: Configuration section names in `GetSection()` are case-insensitive by default in ASP.NET Core. However, it is best practice to use the exact casing from appsettings.json for clarity and maintainability.
- Evaluation: Using `Configure<T>()` with `GetSection()` (rather than manual property-by-property binding) leverages ASP.NET Core's built-in configuration binder, reducing boilerplate code and ensuring all properties are bound automatically including nested collections like `List<TransitionRule>`.

## Technology
C#, .NET 10, ASP.NET Core Minimal API, IOptions<T> Pattern, Configuration Binding, SQLite
