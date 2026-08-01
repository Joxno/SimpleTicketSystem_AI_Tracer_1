# Configure MudBlazor in Blazor WebAssembly Frontend Project

## Ticket ID
PH11-T02

## Ticket Title
Configure MudBlazor Services and Assets in Program.cs and index.html

## Description & Scope

Register MudBlazor services in the Blazor WebAssembly `Program.cs` startup configuration and add the required CSS/JS asset references to `wwwroot/index.html`. This enables MudBlazor components to render correctly with Material Design styling throughout the frontend application.

This ticket follows PH11-T01 (which added the MudBlazor NuGet package) and prepares the foundation for all subsequent UI development in Phases 12-14.

**In Scope:**
- Register MudBlazor DI services (`AddMudServices()`) in `SimpleTicketSystem.Frontend/Program.cs`
- Add MudBlazor CSS stylesheet reference to `wwwroot/index.html`
- Add the MudBlazor Browser Font CSS (for Material Icons) to `wwwroot/index.html`
- Add `@using MudBlazor` to `_Imports.razor` for implicit component resolution
- Verify that the application builds and starts with MudBlazor styling active

**Out of Scope:**
- Creating UI pages or components using MudBlazor (Phase 12+)
- Configuring custom themes, palettes, or options (future enhancement)
- Adding MudBlazor Snackbar service registration (PH14-T01)

## Implementation Steps

### Phase 1: Register MudBlazor Services in Program.cs

- Step 1. Add the `using` directive for MudBlazor at the top of `SimpleTicketSystem.Frontend/Program.cs`. Insert the line after the existing using statements and before `var t_Builder = ...`:

```csharp
using MudBlazor;
```

This import is required so that the `AddMudServices()` extension method on `IServiceCollection` resolves correctly.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. Call `builder.Services.AddMudServices()` in `SimpleTicketSystem.Frontend/Program.cs` to register all MudBlazor DI services. Insert this line after the existing `AddHttpClient` registration block (after line 17) and before `await t_Builder.Build().RunAsync()`:

```csharp
t_Builder.Services.AddMudServices();
```

This registers MudBlazor's internal services including dialog, navigation, overlay, snackbar, tooltip, and other infrastructure components required for the component library to function. The `AddMudServices()` call uses default configuration (default dark/light theme with standard palette), which is appropriate for initial setup. Custom theming can be added later via `AddMudServices(options => { ... })` or `AddMudServices(new MudBlazorOptions { ... })`.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, troubleshooting-blazor-wasm

### Phase 2: Add MudBlazor CSS/JS References to index.html

- Step 3. Add the MudBlazor Browser Font CSS link in `SimpleTicketSystem.Frontend/wwwroot/index.html` inside the `<head>` element. Insert this line after the existing stylesheet links (after line 13) to load Material Icons font required by MudBlazor components:

```html
<link rel="stylesheet" href="https://fonts.googleapis.com/css?family=Roboto:300,400,500,700&display=swap" />
```

This loads the Roboto font family which is the default typeface used by Material Design and expected by MudBlazor's styling system. Without this, text rendering may appear inconsistent with component design expectations.

- Relevant Skills: setup-blazor-wasm-project

- Step 4. Add the MudBlazor CSS stylesheet reference in `SimpleTicketSystem.Frontend/wwwroot/index.html` inside the `<head>` element. Insert this line after the Roboto font link added in Step 3:

```html
<link rel="stylesheet" href="_content/MudBlazor/MudBlazor.min.css" />
```

This references the MudBlazor compiled CSS bundle served via Blazor's `_content` static file convention. The package name `MudBlazor` maps to the library root, and `MudBlazor.min.css` is the minified stylesheet containing all component styles including layout, form controls, tables, dialogs, etc.

- Relevant Skills: setup-blazor-wasm-project

### Phase 3: Add Implicit Using in _Imports.razor

- Step 5. Add `@using MudBlazor` to `SimpleTicketSystem.Frontend/_Imports.razor` so that all Razor pages and components can use MudBlazor components without explicit namespace imports. Append this line at the end of the file:

```razor
@using MudBlazor
```

This enables direct usage of components like `<MudButton>`, `<MudTable>`, `<MudTextField>`, etc., in any `.razor` file without adding individual `@using` directives. This is a standard Blazor pattern for library component availability.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Build and Verify Integration

- Step 6. Build the Frontend project to confirm that all MudBlazor configuration changes compile correctly:

```bash
dotnet build SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj
```

The build must succeed with zero compilation errors. This verifies that `AddMudServices()` resolves, the using directives are correct, and no conflicts exist between MudBlazor and existing packages (Bootstrap, Aspire gateway configuration, etc.). Note that Bootstrap CSS is already present in index.html; this is acceptable as both can coexist, though future work may evaluate whether to keep both or migrate fully to MudBlazor styling.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, dotnet-library-guidelines

### Phase 5: Runtime Verification

- Step 7. Start the AppHost and verify that the frontend application loads with MudBlazor styling active:

```bash
dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj
```

Navigate to the Frontend URL (as shown in the Aspire dashboard or console output). The application should load without JavaScript errors related to missing MudBlazor assets. Check the browser developer tools Network tab to confirm that `MudBlazor.min.css` and the Roboto font are loaded successfully with HTTP 200 status codes.

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Inspect `SimpleTicketSystem.Frontend/Program.cs` to confirm it contains both `using MudBlazor;` and the call `t_Builder.Services.AddMudServices();`.
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/wwwroot/index.html` to confirm it contains the Roboto font link (`https://fonts.googleapis.com/css?family=Roboto:...`) and the MudBlazor CSS link (`_content/MudBlazor/MudBlazor.min.css`).
- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/_Imports.razor` to confirm it contains `@using MudBlazor`.
- Verification Step 4. Run `dotnet build SimpleTicketSystem.Frontend/SimpleTicketSystem.Frontend.csproj` and confirm zero compilation errors.
- Verification Step 5. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost/SimpleTicketSystem.AppHost.csproj`, navigate to the Frontend URL, and verify no JavaScript console errors related to MudBlazor missing assets appear in browser dev tools.

## Depends On
PH11-T01 (Add MudBlazor NuGet Package — the package must be referenced before services can be registered)

## References
- [MudBlazor Getting Started - Installation](https://mudblazor.com/getting-started/install) - Official installation guide covering service registration, CSS/JS references, and font setup for Blazor WebAssembly
- [MudBlazor AddMudServices API](https://mudblazor.com/features/add-mud-services) - Documentation for the `AddMudServices()` extension method including configuration options
- Consideration: The existing Bootstrap CSS reference in index.html (`lib/bootstrap/dist/css/bootstrap.min.css`) may cause style conflicts with MudBlazor. For now both are kept to avoid breaking any existing styling. A future ticket should evaluate whether to remove Bootstrap entirely or use it selectively alongside MudBlazor.
- Evaluation: Default MudBlazor theme (with standard palette and options) is used for initial setup rather than a custom `MudBlazorOptions` configuration, keeping the implementation simple. Custom theming can be added later when design requirements are clearer.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Azure Aspire
