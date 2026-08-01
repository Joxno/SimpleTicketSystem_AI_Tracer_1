# Add Swagger/OpenAPI NuGet Package for API Documentation

## Ticket ID
PH7-T01

## Ticket Title
Add Swashbuckle.AspNetCore to the Api Project for Interactive API Documentation and Testing via Swagger UI

## Description & Scope

Add the `Swashbuckle.AspNetCore` NuGet package to the `SimpleTicketSystem.Api` project to enable OpenAPI document generation and an interactive Swagger UI at `/swagger`. This provides a browsable, testable API documentation interface that auto-generates from controller routes, DTOs, and XML comments. The Swagger UI will be enabled only in the Development environment to avoid exposing API internals in production.

**In Scope:**
- Add `Swashbuckle.AspNetCore` NuGet package to `SimpleTicketSystem.Api.csproj`
- Register Swashbuckle services (`AddSwaggerGen`) in `Program.cs`
- Enable Swagger middleware (`UseSwagger`, `UseSwaggerUI`) in the development environment block in `Program.cs`
- Configure XML comment generation in `.csproj` for rich API documentation
- Verify Swagger UI is accessible at `/swagger`

**Out of Scope:**
- Creating controllers or endpoints (covered by PH7-T02 through PH7-T08)
- Customizing Swagger themes, security schemes, or API key authentication
- XML comment writing on individual methods (will be done per-ticket as controllers are built)
- Replacing the existing `AddOpenApi()` / `MapOpenApi()` calls — Swashbuckle will coexist alongside the built-in .NET 10 OpenAPI support

## Implementation Steps

### Phase 1: Add NuGet Package

- Step 1. Run the following command in the project root to add the Swashbuckle.AspNetCore metapackage to the Api project:

```bash
dotnet add SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj package Swashbuckle.AspNetCore
```

This installs the latest stable version of `Swashbuckle.AspNetCore`, which includes the three sub-packages: `Swashbuckle.AspNetCore.Swagger` (object model + middleware), `Swashbuckle.AspNetCore.SwaggerGen` (document generator from routes/controllers/models), and `Swashbuckle.AspNetCore.SwaggerUI` (embedded Swagger UI tool).

- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 2: Enable XML Comment Generation in Project File

- Step 2. Edit `SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and add a `<GenerateDocumentationFile>` property inside the `<PropertyGroup>` element to enable XML documentation output:

```xml
<PropertyGroup>
    <!-- existing properties -->
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
</PropertyGroup>
```

This tells the C# compiler to emit an XML file (e.g., `SimpleTicketSystem.Api.xml`) containing all `///` XML comments from the source code. Swashbuckle will consume this file to populate parameter descriptions, return value explanations, and endpoint summaries in the Swagger UI.

- Relevant Skills: csharp-code-style, setup-dotnet-project

### Phase 3: Register Swashbuckle Services in Program.cs

- Step 3. In `SimpleTicketSystem.Api/Program.cs`, add `builder.Services.AddSwaggerGen()` after the existing service registrations (e.g., after `AddOpenApi()`). Also configure it to include XML comments from the current assembly:

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.IncludeXmlComments(XmlCommentFilePath);
});
```

Where `XmlCommentFilePath` is a helper that resolves the correct path to the generated XML file. Add this helper method above the service registration:

```csharp
static string XmlCommentFilePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SimpleTicketSystem.Api.xml");
```

The `IncludeXmlComments` call tells Swashbuckle to read the compiler-generated XML documentation and merge it into the OpenAPI document. This ensures that XML comments written on controllers, actions, and DTOs appear in the Swagger UI descriptions.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 4: Add Swagger Middleware to the HTTP Pipeline

- Step 4. In `SimpleTicketSystem.Api/Program.cs`, inside the existing `if (t_App.Environment.IsDevelopment())` block (or create one if needed), add the Swagger middleware calls after `MapOpenApi()`:

```csharp
if (t_App.Environment.IsDevelopment())
{
    t_App.MapOpenApi();
    t_App.UseSwagger();
    t_App.UseSwaggerUI();
}
```

The order matters: `UseSwagger()` must come before `UseSwaggerUI()`. `UseSwagger()` registers the middleware that generates and serves the OpenAPI JSON document at `/swagger/v1/swagger.json`. `UseSwaggerUI()` serves the interactive Swagger UI page at `/swagger` that reads from this JSON endpoint. Both are gated behind the Development environment check so they do not expose API internals in production deployments.

- Relevant Skills: csharp-code-style, best-practices-dotnet-web-api

### Phase 5: Verify Build and Swagger UI Accessibility

- Step 5. Build the Api project to confirm there are no compilation errors from the new package or configuration changes:

```bash
dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj
```

Then start the API and verify that Swagger UI loads at `https://localhost:<port>/swagger`. The page should display any registered endpoints (even if empty initially, since controllers are not yet defined in PH7-T02). The key verification is that the Swagger UI page renders without errors.

- Relevant Skills: csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` and confirm zero compilation errors.
- Verification Step 2. Start the API with `dotnet run --project SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` in Development mode, then navigate to `/swagger` in a browser and confirm the Swagger UI page loads successfully.
- Verification Step 3. Check that the OpenAPI JSON document is accessible at `/swagger/v1/swagger.json` by fetching it with `curl` or a browser and confirming valid JSON output.
- Verification Step 4. Inspect `SimpleTicketSystem.Api/SimpleTicketSystem.Api.csproj` to confirm `<GenerateDocumentationFile>true</GenerateDocumentationFile>` is present in the PropertyGroup.

## Depends On
PH6-T13 (TicketService registered in DI container — required before building controllers that consume it)

## References
- [Get started with Swashbuckle and ASP.NET Core](https://learn.microsoft.com/aspnet/core/tutorials/getting-started-with-swashbuckle?view=aspnetcore-8.0#add-and-configure-swagger-middleware) - Official Microsoft guide for adding and configuring Swagger middleware in ASP.NET Core
- [Swashbuckle.AspNetCore on GitHub](https://github.com/domaindrivendev/Swashbuckle.AspNetCore) - Source repository with configuration examples and changelog
- Consideration: In .NET 9 and later, ASP.NET Core includes built-in OpenAPI support (`AddOpenApi` / `MapOpenApi`). Swashbuckle is no longer included by default but remains available as a community package. Both can coexist — the built-in OpenAPI generates documents while Swashbuckle provides the interactive Swagger UI for local testing.
- Consideration: XML comment generation adds a small compile-time overhead but is essential for meaningful API documentation. Ensure `<NoWarn>$(NoWarn);1591</NoWarn>` is NOT added, as missing XML comments should be treated as a code quality signal to document public APIs.
- Evaluation: Swashbuckle was selected over NSwag because it has broader community adoption, simpler configuration for Minimal API + controller hybrid projects, and better integration with the existing ASP.NET Core middleware pipeline already in use by the project.

## Technology
C#, .NET 10, ASP.NET Core, Swashbuckle.AspNetCore, OpenAPI, Swagger UI
