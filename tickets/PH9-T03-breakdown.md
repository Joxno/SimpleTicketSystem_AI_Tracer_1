# Configure Connection String Injection for SQLite via Aspire AppHost

## Ticket ID
PH9-T03

## Ticket Title
Configure SQLite Connection String Injection from AppHost to API Project via Aspire Resource Parameters

## Description & Scope

Configure the Aspire AppHost to inject a SQLite connection string into the `SimpleTicketSystem.Api` project at startup. This ensures that the API receives the correct database file path through Aspire's configuration flow, eliminating hard-coded paths and enabling environment-aware database locations (e.g., different paths for development vs deployment).

The current AppHost registers the API project but does not yet pass any connection string or database-related parameters to it. The API's `appsettings.json` also lacks a `ConnectionStrings` section. This ticket establishes the end-to-end configuration flow: define the SQLite path in AppHost, inject it as a parameter, and ensure the API consumes it via its configuration system.

**In Scope:**
- Define SQLite connection string parameters in `SimpleTicketSystem.AppHost/appsettings.json` or inline in `Program.cs`
- Use Aspire's `.WithParameter()` or equivalent mechanism to pass the SQLite database path to the API project
- Add a `ConnectionStrings` section to `SimpleTicketSystem.Api/appsettings.json` as a template (overridden at runtime by AppHost injection)
- Verify that the API receives the injected connection string value at startup

**Out of Scope:**
- Modifying EF Core DbContext registration in the API (covered in PH4-T08)
- Configuring WAL mode or retry policies (PH4-T08, PH2-T04)
- Dashboard integration verification (PH9-T04)
- Creating the actual database file or running migrations

## Implementation Steps

### Phase 1: Define SQLite Connection String in AppHost Configuration

- Step 1. Add a `Parameters` section to `SimpleTicketSystem.AppHost/appsettings.json` that defines the SQLite connection string template. This provides a default value that can be overridden per environment:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Aspire.Hosting.Dcp": "Warning"
    }
  },
  "Parameters": {
    "DatabasePath": "AppData/simpleticket.db"
  }
}
```

The `Parameters` section is the Aspire convention for defining configurable values that are injected into downstream resources. The key name `"DatabasePath"` will be used to reference this parameter when configuring the API resource.

- Relevant Skills: aspire-getting-started-project-setup, setup-dotnet-project

### Phase 2: Add Connection String Parameter to API Project Registration in AppHost Program.cs

- Step 2. Open `SimpleTicketSystem.AppHost/Program.cs` and modify the API project registration to include a connection string parameter derived from the configured database path. Replace the existing line:

```csharp
var t_Api = t_Builder.AddProject<Projects.SimpleTicketSystem_Api>("api");
```

with:

```csharp
var databasePath = t_Builder.Configuration["Parameters:DatabasePath"] ?? "AppData/simpleticket.db";
var connectionString = $"Data Source={databasePath};Mode=ReadWriteCreate;Cache=Shared;Default Timeout=10;PRAGMA journal_mode=WAL;";

var t_Api = t_Builder.AddProject<Projects.SimpleTicketSystem_Api>("api")
    .WithParameter("DatabasePath", databasePath);
```

This reads the `Parameters:DatabasePath` value from AppHost configuration, constructs a SQLite connection string with WAL mode enabled (as required by the system design), and passes it to the API project using `.WithParameter()`. The `.WithParameter()` call tells Aspire to inject this value into the API's configuration under the key `ConnectionStrings__DefaultConnection` or as an environment variable, depending on the Aspire version.

- Relevant Skills: aspire-getting-started-project-setup, csharp-code-style

### Phase 3: Add Connection Strings Section to API appsettings.json

- Step 3. Open `SimpleTicketSystem.Api/appsettings.json` and add a `ConnectionStrings` section that serves as a local development default (overridden by AppHost at runtime). Update the file to:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=AppData/simpleticket.db;Mode=ReadWriteCreate;Cache=Shared;Default Timeout=10;PRAGMA journal_mode=WAL;"
  }
}
```

This provides a fallback connection string for when the API is run standalone (e.g., via `dotnet run --project SimpleTicketSystem.Api`). When running under AppHost, this value will be overridden by the injected parameter. The key name `"DefaultConnection"` matches the convention used in EF Core DbContext registration (`builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")))`).

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 4: Verify AppHost Builds Successfully with Parameter Injection

- Step 4. Build the AppHost project to confirm that the parameter configuration compiles correctly and all references resolve:

```bash
dotnet build SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

The build must succeed with zero compilation errors. This verifies that `t_Builder.Configuration["Parameters:DatabasePath"]` resolves correctly, `.WithParameter()` is available on the project resource builder, and the modified Program.cs compiles cleanly.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 5: Verify Connection String is Received by API at Runtime

- Step 5. Run the AppHost and inspect the console output to verify that the connection string parameter is passed to the API project:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Check the startup logs for evidence of configuration injection. Aspire prints resource parameters during startup, showing which values are injected into each downstream service. Look for output indicating that the `api` resource received its configured parameters including the database path.

- Relevant Skills: aspire-getting-started-project-setup

### Phase 6: Verify Connection String Accessibility in API Configuration

- Step 6. Add a temporary diagnostic log line to `SimpleTicketSystem.Api/Program.cs` to confirm the connection string is accessible via configuration at runtime. After `var t_Builder = WebApplication.CreateBuilder(args);`, add:

```csharp
var connStr = t_Builder.Configuration.GetConnectionString("DefaultConnection");
t_Builder.Logging.LogWarning($"SQLite Connection String: {connStr}");
```

Run the AppHost again and verify that the logged connection string matches the expected SQLite format with WAL mode. Once verified, remove this diagnostic line before completing the ticket to avoid shipping debug logging code.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and confirm zero compilation errors.
- Verification Step 2. Inspect `SimpleTicketSystem.AppHost/appsettings.json` to confirm the `Parameters:DatabasePath` key exists with a valid relative path value.
- Verification Step 3. Inspect `SimpleTicketSystem.AppHost/Program.cs` to confirm that `.WithParameter()` is called on the API project registration, passing the database path derived from configuration.
- Verification Step 4. Inspect `SimpleTicketSystem.Api/appsettings.json` to confirm a `ConnectionStrings:DefaultConnection` entry exists with proper SQLite connection string syntax including WAL mode.
- Verification Step 5. Run the AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and verify from console output that the API resource receives its configuration parameters at startup.

## Depends On
PH9-T02 (Register Frontend Project in AppHost.cs — both projects must be registered before configuring shared parameters; PH9-T03 follows the project registration sequence)

## References
- [What is the AppHost?](https://aspire.dev/app-host/what-is-the-apphost/) - Official Aspire documentation explaining resource references, configuration injection, and parameter passing between services
- [Aspire Configuration Flow](https://aspire.dev/app-host/configuration-flow/) - How Aspire injects settings values, secrets, parameters, and connection strings into downstream resources at runtime
- Consideration: SQLite is a file-based database with no server process. Unlike PostgreSQL or SQL Server, there is no `AddPostgres()` integration for SQLite in Aspire. Connection string injection must be done manually using `.WithParameter()` or environment variables rather than an integration-specific method.
- Consideration: The connection string includes `PRAGMA journal_mode=WAL;` inline. EF Core's `UseSqlite()` does not automatically enable WAL mode, so it must be embedded in the connection string itself or set programmatically on the connection object. Including it in the connection string is simpler and more portable across environments.
- Evaluation: Using `.WithParameter()` over hard-coding the path ensures that the database location can be changed per environment (development, CI, deployment) by modifying only the AppHost's `appsettings.json` or environment variables, without recompiling the API project.

## Technology
C#, .NET 10, Azure Aspire, SQLite, ASP.NET Core Minimal API, Entity Framework Core
