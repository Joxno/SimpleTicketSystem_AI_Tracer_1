# Add MudBlazor Snackbar for Toast Notifications

## Ticket ID
PH14-T01

## Ticket Title
Add MudBlazor Snackbar Service and Helper Methods for Toast Notifications in Blazor Frontend

## Description & Scope

Register the MudBlazor Snackbar service in the DI container and add the `MudSnackbarProvider` component to the application layout so that toast notifications can be displayed anywhere in the Blazor WebAssembly frontend. Create a reusable helper class (`NotificationHelper`) with typed methods for showing success, error, info, and warning toasts. This establishes the notification infrastructure consumed by subsequent tickets (PH14-T02 HTTP error interceptor, PH13-T05 create submission handler, PH13-T08 update submission handler, etc.).

**In Scope:**
- Register MudBlazor snackbar service in `Program.cs` via `AddMudServices()` if not already present
- Add `<MudSnackbarProvider />` to the application root (`App.razor`) or main layout (`MainLayout.razor`)
- Create a `NotificationHelper` class with static-like convenience methods for showing toasts of different severities (Success, Error, Info, Warning)
- Verify that toasts render correctly when triggered programmatically

**Out of Scope:**
- HTTP error interceptor integration in TicketApiClient (PH14-T02)
- Global error boundary component (PH14-T03)
- Status badge color coding (PH14-T04)
- Loading spinners for async operations (PH14-T05)

## Implementation Steps

### Phase 1: Register MudBlazor Snackbar Service in DI Container

- Step 1. Check if `MudBlazor` services are already registered in `SimpleTicketSystem.Frontend/Program.cs`. If the line `t_Builder.Services.AddMudServices();` is absent, add it after the existing `AddHttpClient` call and before `await t_Builder.Build().RunAsync();`. This registers `IMudSnackbar`, `MudDialogService`, and all other MudBlazor infrastructure services required for snackbar functionality.

```csharp
// Add this line in Program.cs if not already present:
t_Builder.Services.AddMudServices();
```

If `AddMudServices()` is already present (from PH11-T02), skip this step — the snackbar service is already available for DI injection.

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 2: Add MudSnackbarProvider to Application Layout

- Step 2. Open `SimpleTicketSystem.Frontend/App.razor` and add `<MudSnackbarProvider />` inside the `<Router>` element but outside of any page-specific content area. Place it after the `<FocusOnNavigate>` closing tag so that snackbar elements are rendered at the top level of the component tree, ensuring toasts appear above all pages regardless of which route is active.

```razor
<Router AppAssembly="@typeof(App).Assembly" NotFoundPage="typeof(Pages.NotFound)">
    <Found Context="routeData">
        <RouteView RouteData="@routeData" DefaultLayout="@typeof(MainLayout)"/>
        <FocusOnNavigate RouteData="@routeData" Selector="h1" />
    </Found>
    <MudSnackbarProvider />
</Router>
```

The `MudSnackbarProvider` component is the DOM anchor that renders snackbar toast elements. Without it, calling `_snackbar.Add()` will have no visual effect even though the service is registered in DI. Placing it inside `<Router>` ensures it is part of the Blazor rendering tree for all routes.

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 3: Create NotificationHelper Class

- Step 3. Create a new file at `SimpleTicketSystem.Frontend/Services/NotificationHelper.cs`. Define a class that wraps `IMudSnackbar` with typed convenience methods for each severity level. This class will be registered as a scoped service and injected into pages that need to display toast notifications.

```csharp
using MudBlazor;
using Microsoft.Extensions.Logging;

namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Helper class for displaying snackbar toast notifications across the application.
/// </summary>
public class NotificationHelper
{
    private readonly IMudSnackbar _snackbar;
    private readonly ILogger<NotificationHelper> _logger;

    public NotificationHelper(IMudSnackbar snackbar, ILogger<NotificationHelper> logger)
    {
        _snackbar = snackbar;
        _logger = logger;
    }

    public void ShowSuccess(string message)
    {
        _logger.LogInformation("Toast notification (success): {Message}", message);
        _snackbar.Add(message, Severity.Success);
    }

    public void ShowError(string message)
    {
        _logger.LogWarning("Toast notification (error): {Message}", message);
        _snackbar.Add(message, Severity.Error);
    }

    public void ShowInfo(string message)
    {
        _logger.LogInformation("Toast notification (info): {Message}", message);
        _snackbar.Add(message, Severity.Info);
    }

    public void ShowWarning(string message)
    {
        _logger.LogWarning("Toast notification (warning): {Message}", message);
        _snackbar.Add(message, Severity.Warning);
    }
}
```

Each method logs the toast message at an appropriate log level for telemetry visibility in the Aspire Dashboard, then calls `_snackbar.Add()` with the corresponding `Severity` enum value. This dual approach ensures that notifications are both visible to users and captured in application logs for debugging.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Register NotificationHelper in DI Container

- Step 4. In `SimpleTicketSystem.Frontend/Program.cs`, add the scoped service registration for `NotificationHelper` after the `AddMudServices()` call (or after `AddHttpClient` if snackbar is already registered). Use `AddScoped` lifetime since each Blazor component instance gets its own service scope, and the notification helper holds a reference to `IMudSnackbar` which is also scoped.

```csharp
t_Builder.Services.AddScoped<NotificationHelper>();
```

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 5: Add Using Directive for MudBlazor in _Imports.razor

- Step 5. Check `SimpleTicketSystem.Frontend/_Imports.razor` and verify that `@using MudBlazor` is present. If absent (e.g., if PH11-T02 did not add it globally), add the using directive so that `Severity`, `IMudSnackbar`, and other MudBlazor types resolve without fully qualified names in component files.

```razor
@using MudBlazor
```

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 6: Verify Build Compiles Cleanly

- Step 6. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that: (a) `NotificationHelper` compiles with correct using directives for `MudBlazor` and `Microsoft.Extensions.Logging`, (b) `Program.cs` has valid service registrations, (c) `App.razor` renders `<MudSnackbarProvider />` without type resolution errors, (d) the MudBlazor NuGet package is present in the Frontend project (from PH11-T01).

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 7: Verify Toast Notifications Render at Runtime

- Step 7. Add a temporary test button to `SimpleTicketSystem.Frontend/Pages/Home.razor` to manually trigger each toast severity and verify visual rendering. This is a development-only verification step — remove the test button after confirming toasts work correctly.

```razor
@inject NotificationHelper _notification

<MudButton OnClick="ShowSuccessToast" Color="Color.Success">Test Success</MudButton>
<MudButton OnClick="ShowErrorToast" Color="Color.Error">Test Error</MudButton>
<MudButton OnClick="ShowInfoToast" Color="Color.Info">Test Info</MudButton>
<MudButton OnClick="ShowWarningToast" Color="Color.Warning">Test Warning</MudButton>

@code {
    private void ShowSuccessToast() => _notification.ShowSuccess("Operation completed successfully!");
    private void ShowErrorToast() => _notification.ShowError("An error occurred during the operation.");
    private void ShowInfoToast() => _notification.ShowInfo("Informational message for the user.");
    private void ShowWarningToast() => _notification.ShowWarning("Please review this warning before proceeding.");
}
```

Start the AppHost and navigate to `/` (Home page). Click each button and verify:

1. A toast notification appears in the bottom-right corner of the viewport
2. Each severity displays with its distinct color (Success=green, Error=red, Info=blue, Warning=orange)
3. The toast auto-dismisses after a few seconds
4. Multiple toasts stack vertically without overlapping incorrectly

After verification, remove the test buttons from `Home.razor` and restore it to its original state.

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Program.cs` and confirm it contains: (a) `AddMudServices()` call, (b) `AddScoped<NotificationHelper>()` registration
- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/App.razor` and confirm `<MudSnackbarProvider />` is present inside the `<Router>` element
- Verification Step 4. Inspect `SimpleTicketSystem.Frontend/Services/NotificationHelper.cs` and confirm it has: (a) constructor accepting `IMudSnackbar` and `ILogger<NotificationHelper>`, (b) four methods (`ShowSuccess`, `ShowError`, `ShowInfo`, `ShowWarning`) each calling `_snackbar.Add()` with the correct `Severity` enum value
- Verification Step 5. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to Home page, and manually trigger a toast (using temporary test code) to confirm it renders visually in the browser

## Depends On
PH13-T09 (Add Delete Confirmation Dialog — completes Phase 13 CRUD pages; PH14-T01 provides notification infrastructure needed by subsequent Phase 14 tickets)

## References
- [MudBlazor Snackbar Documentation](https://mudblazor.com/components/snackbar) — Official guide for IMudSnackbar service registration, MudSnackbarProvider placement, and usage patterns
- [MudBlazor Severity Enum](https://mudblazor.com/api/severity) — Reference for Severity.Success, Severity.Error, Severity.Info, Severity.Warning values
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) — Toast notification expectations from the system specification
- [Implementation Plan Phase 14](implementation_plan.md#phase-14-blazor-frontend---error-handling-and-polish) — PH14-T01 is the first ticket in the error handling and polish phase
- Consideration: `MudSnackbarProvider` must be placed at a high level in the component tree (inside `<Router>`, not inside a page or layout). If placed too deep, toasts may fail to render when navigating between pages because the provider gets disposed with its parent scope.
- Evaluation: A dedicated `NotificationHelper` class was chosen over injecting `IMudSnackbar` directly into each page. This centralizes toast logic, adds logging for telemetry, and provides a consistent API across all pages — reducing boilerplate and ensuring uniform notification behavior throughout the application.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, IMudSnackbar
