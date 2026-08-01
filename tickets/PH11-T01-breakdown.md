# Add MudBlazor NuGet Package to Blazor WebAssembly Frontend Project

## Ticket ID
PH11-T01

## Ticket Title
Add MudBlazor NuGet Package to Frontend Project for UI Component Library

## Description & Scope

Add the MudBlazor NuGet package to the `SimpleTicketSystem.Frontend` project, establishing the foundation for the Material Design component library that will be used throughout the Blazor WebAssembly frontend application. This is the first ticket in Phase 11 (Blazor WASM Frontend - Foundation) and provides the UI building blocks required by all subsequent frontend tickets.

The MudBlazor package must be added as a NuGet dependency, verified to restore correctly, and confirmed to integrate with the existing Blazor WebAssembly project structure without breaking compilation or startup behavior.

**In Scope:**
- Add `MudBlazor` NuGet package reference to `SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj`
- Verify successful package restoration
- Verify that MudBlazor components compile correctly in Razor files by adding a basic usage test
- Confirm the frontend project still builds and runs after the package addition

**Out of Scope:**
- Configuring MudBlazor services in `Program.cs` (PH11-T02)
- Adding MudBlazor CSS/JS references to `index.html` (PH11-T02)
- Creating UI pages or components using MudBlazor (Phase 12+)

## Implementation Steps

### Phase 1: Add MudBlazor Package Dependency

- Step 1. Add the `MudBlazor` NuGet package to the Frontend project using the dotnet CLI. Run from the solution root directory:

```bash
dotnet add SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj package MudBlazor
```

This command adds a `<PackageReference Include="MudBlazor" Version="..." />` entry to `SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj`. The dotnet CLI will resolve the latest stable version compatible with .NET 10. Verify that the added version is MudBlazor 8.x (the series supporting .NET 10 / Blazor WebAssembly). If an incompatible version is selected, pin explicitly:

```bash
dotnet add SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj package MudBlazor --version 8.0.0
```

- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines, setup-blazor-wasm-project

### Phase 2: Verify Package Restoration

- Step 2. Restore packages for the Frontend project to confirm that MudBlazor and all its transitive dependencies resolve without conflict:

```bash
dotnet restore SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj
```

The restore must complete with zero errors. Check the output for any version conflicts or incompatible package references. The existing packages in the Frontend project (`Microsoft.AspNetCore.Components.WebAssembly`, `Microsoft.AspNetCore.Components.WebAssembly.DevServer`, `Microsoft.Extensions.Configuration.EnvironmentVariables`, `Microsoft.Extensions.Http`) are all compatible with MudBlazor, so no conflict is expected.

- Relevant Skills: setup-dotnet-project, dotnet-library-guidelines

### Phase 3: Verify Build Compilation with MudBlazor

- Step 3. Build the Frontend project to confirm that adding MudBlazor does not break compilation:

```bash
dotnet build SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj
```

The build must succeed with zero compilation errors and zero warnings (treat warnings as errors may be enabled by project settings). This verifies that MudBlazor integrates cleanly with the existing Blazor WebAssembly host setup, including `OverrideHtmlAssetPlaceholders` and the Aspire JavaScript initializer configuration.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Verify MudBlazor Component Availability in Razor Files

- Step 4. Add a temporary test component to verify that MudBlazor components are accessible from Razor markup. Create a new file `SimpleTicketSystem.Frontend/Pages/MudBlazorTest.razor` with the following content:

```razor
@page "/mudblazor-test"
<MudText>Hello, MudBlazor!</MudText>
```

This minimal component uses `<MudText>`, one of the core MudBlazor components. If MudBlazor is properly referenced and its Razor component library is available, this file will compile without errors. The `@using` directive for MudBlazor should be auto-resolved via the NuGet package's implicit usings; if not, add `@using MudBlazor` to `_Imports.razor`.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 5: Rebuild and Verify Test Component Compiles

- Step 5. Rebuild the Frontend project including the new test component:

```bash
dotnet build SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj
```

Confirm that `MudBlazorTest.razor` compiles successfully with no errors about unknown components or missing namespaces. This proves that MudBlazor Razor components are properly registered and available for use in the project.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 6: Clean Up Test Component

- Step 6. Remove the temporary test file created in Step 4, as it is not part of the production application:

```bash
rm SimpleTicketSystem.Frontend/Pages/MudBlazorTest.razor
```

This cleanup ensures no stray routes or components remain in the project after verification. The `/mudblazor-test` route will no longer be accessible.

- Relevant Skills: csharp-code-style

### Phase 7: Final Build Verification

- Step 7. Perform a final clean build of the Frontend project to confirm everything is consistent after cleanup:

```bash
dotnet build SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj
```

The build must succeed with zero errors. The MudBlazor package reference remains in `.csproj`, but no test artifacts are left behind.

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj` to confirm a `<PackageReference Include="MudBlazor" ... />` entry exists with a version compatible with .NET 10 (8.x series).
- Verification Step 2. Run `dotnet build SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj` and confirm zero compilation errors.
- Verification Step 3. Confirm that the file `SimpleTicketSystem.Frontend/Pages/MudBlazorTest.razor` does NOT exist (cleaned up after verification).
- Verification Step 4. Run the AppHost using `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj` and verify that the Frontend project starts without errors, confirming MudBlazor integration does not break application startup.

## Depends On
PH9-T04 (Enable Aspire Dashboard Integration — the AppHost must be fully configured before adding frontend dependencies)

## References
- [MudBlazor NuGet Package](https://www.nuget.org/packages/MudBlazor/) - Official MudBlazor package on NuGet; check for latest stable version compatible with .NET 10
- [MudBlazor Getting Started Guide](https://mudblazor.com/getting-started/install) - Official installation instructions including package addition and service registration steps
- Consideration: MudBlazor adds significant assembly size to the Blazor WebAssembly output. This is expected for a comprehensive component library, but be aware that it increases initial download time. The Aspire gateway and .NET 10 WebCIL format help mitigate this through compression and optimized loading.
- Evaluation: MudBlazor was selected over alternatives (BootstrapBlazor, Radzen, Blazorise) because it provides the most complete Material Design component set with active maintenance, excellent documentation, and first-class Blazor WebAssembly support as confirmed by the project's library guidelines (`dotnet-library-guidelines`).

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, NuGet, Azure Aspire
