# Create AppData Directory on Startup

## Ticket ID
PH15-T02

## Ticket Title
Ensure AppData Directory Exists Before First Database Access in API Program.cs

## Description & Scope

Consolidate and fix the AppData directory creation logic in `SimpleTicketSystem.Api/Program.cs` so that the database data directory is guaranteed to exist before any Entity Framework Core database access occurs. Currently, there are two separate `Directory.CreateDirectory` calls (line 63 and line 99), where line 63 uses a relative path `"AppData"` while the actual database path on line 16 resolves against `AppDomain.CurrentDomain.BaseDirectory`. If the application's working directory differs from its BaseDirectory at runtime, this mismatch causes the AppData folder to be created in the wrong location, leading to silent database file creation failures or data stored outside the expected directory.

This ticket will replace both existing calls with a single, explicit `Directory.CreateDirectory` call that uses the same absolute path derived from `AppDomain.CurrentDomain.BaseDirectory`, placed immediately before the DbContext registration and any database operations.

**In Scope:**
- Remove the duplicate `Directory.CreateDirectory("AppData")` call on line 63 of `Program.cs`
- Update the second `Directory.CreateDirectory` call (line 99) to use an explicit absolute path based on `AppDomain.CurrentDomain.BaseDirectory`
- Ensure this single directory creation call is positioned before any database access (`EnsureCreated`, migrations, etc.)
- Add a comment explaining why this directory must exist before DB operations

**Out of Scope:**
- Creating subdirectories within AppData beyond the top-level folder
- Permission checks or validation that the path is writable (beyond what `Directory.CreateDirectory` provides)
- Configuration-driven data directory location — the path remains hardcoded as `AppData/tickets.db` per existing design

## Implementation Steps

### Phase 1: Remove Redundant Directory Creation Call

- Step 1. Open `SimpleTicketSystem.Api/Program.cs`. Locate line 63 which reads `Directory.CreateDirectory("AppData");`. Delete this entire line, as it uses a relative path that may not match the actual database location when working directory differs from BaseDirectory.

```csharp
// REMOVE THIS LINE (line 63):
// Directory.CreateDirectory("AppData");
```

- Relevant Skills: csharp-code-style, refactoring-helpers

### Phase 2: Update and Position the Directory Creation Call

- Step 2. In `SimpleTicketSystem.Api/Program.cs`, locate the existing `Directory.CreateDirectory` call near line 99 (after `t_App.MapControllers()`). Remove this line entirely — it is placed too late in the pipeline, after endpoints are already mapped but before `t_App.Run()`. The directory must exist before DbContext initialization on line 65 and `EnsureCreated` on line 104.

```csharp
// REMOVE THIS LINE (near line 99):
// Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData"));
```

- Relevant Skills: csharp-code-style, refactoring-helpers

- Step 3. In `SimpleTicketSystem.Api/Program.cs`, insert a new `Directory.CreateDirectory` call immediately after the database path resolution on line 16 and before the DbContext registration on line 65. Place it right after the connection string configuration block (after line 17). This ensures the directory exists before any EF Core operations attempt to access the SQLite file. Use the same absolute path construction as the database path variable for consistency.

```csharp
// Ensure AppData directory exists before any database access
string t_AppDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData");
Directory.CreateDirectory(t_AppDataPath);
```

Insert this block after line 17 (the connection string update line) and before line 20 (`t_Builder.Services.AddControllers()`). This positions the directory creation early in the startup pipeline, well before `AddDbContext` on line 65 or `EnsureCreated` on line 104.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api, design-architecture-configuration

### Phase 3: Verify Path Consistency

- Step 4. Review `SimpleTicketSystem.Api/Program.cs` to confirm that all references to the AppData directory use the same base path (`AppDomain.CurrentDomain.BaseDirectory`). Specifically verify:
  - Line 16: `t_DbPath` uses `Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData", "tickets.db")` — this is correct and unchanged.
  - The new `Directory.CreateDirectory` call on the inserted lines also uses `Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AppData")` — confirming path alignment.

- Relevant Skills: csharp-code-style, troubleshooting-aspnetcore

## Verification

- Verification Step 1. **Build verification:** Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` from the solution root and confirm zero compilation errors. The modified Program.cs must compile cleanly with no warnings.

- Verification Step 2. **Code inspection — single directory creation:** Open `SimpleTicketSystem.Api/Program.cs` and verify that there is exactly ONE `Directory.CreateDirectory` call in the file, using an absolute path derived from `AppDomain.CurrentDomain.BaseDirectory`. No relative-path `CreateDirectory("AppData")` calls should remain.

- Verification Step 3. **Code inspection — correct placement:** Verify that the `Directory.CreateDirectory` call appears BEFORE `t_Builder.Services.AddDbContext<AppDbContext>` (line 65) and before the `using` block that calls `EnsureCreated()` (line 101). The directory must be created before any database access attempt.

- Verification Step 4. **Runtime verification — normal startup:** Start the API by running `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj`. Confirm the application starts without errors and the SQLite database file is created at the expected absolute path under `<BaseDirectory>/AppData/tickets.db`.

- Verification Step 5. **Runtime verification — different working directory:** Simulate a scenario where the working directory differs from BaseDirectory by running `pwsh -Command "dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj"`. Confirm that the AppData directory and database file are still created under the application's BaseDirectory, not under `AppData`.

## Depends On
PH15-T01 (Add Runtime Security Warning in Program.cs) — this ticket modifies the same section of `Program.cs` and should be applied after PH15-T01 to avoid conflicting edits.

## References
- [System.IO.Directory.CreateDirectory](https://learn.microsoft.com/en-us/dotnet/api/system.io.directory.createdirectory) - Creates directories at the specified path; does nothing if directory already exists, making it safe to call unconditionally.
- [AppDomain.CurrentDomain.BaseDirectory](https://learn.microsoft.com/en-us/dotnet/api/system.appdomain.basedirectory) - Returns the base directory used by the assembly loader to resolve assemblies; reliable for locating application data regardless of working directory.
- Consideration: `Directory.CreateDirectory` is idempotent — calling it when the directory already exists is a no-op with no error. This makes it safe to call on every startup without conditional checks.
- Consideration: The AppData path is intentionally NOT configured via appsettings.json because SQLite's file-based nature means the database path must be known at compile time for EF Core migrations and connection string building. A config-driven path would require dynamic DbContext reconfiguration, adding unnecessary complexity.
- Evaluation: Alternative approaches considered include using `IHostEnvironment.ContentRootPath` instead of `AppDomain.CurrentDomain.BaseDirectory`. However, `BaseDirectory` is more reliable in Aspire-hosted scenarios where the API project runs as a child process and ContentRootPath may not reflect the actual deployment location.

## Technology
C#, .NET 10, ASP.NET Core, Entity Framework Core, SQLite, System.IO.Directory, Program.cs startup pipeline
