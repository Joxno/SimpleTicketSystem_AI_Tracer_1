# Add Global Error Boundary Component

## Ticket ID
PH14-T03

## Ticket Title
Add Global Error Boundary Component with Custom Recovery UI in Blazor WebAssembly Frontend

## Description & Scope

Wrap the application content in a global `ErrorBoundary` component so that unhandled exceptions thrown by any child component are caught and displayed with a user-friendly recovery UI instead of crashing the entire application. Create a custom error boundary class (`GlobalErrorBoundary`) that inherits from `ErrorBoundary`, logs errors via `ILogger`, and provides a "Recover" button to reset the error state when the user navigates away or explicitly clears it.

**In Scope:**
- Create a custom `GlobalErrorBoundary` component (as a `.razor` file) inheriting from `ErrorBoundary` with custom error content and logging in `OnErrorAsync`
- Place the global error boundary in `MainLayout.razor` wrapping the `@Body` content so it covers all routed pages
- Implement a recovery mechanism: call `Recover()` on navigation via `OnParametersSet` to clear stale error state when user navigates to a new page
- Style the error UI with MudBlazor components for visual consistency (alert card, icon, recover button)
- Verify that unhandled exceptions in child components are caught and displayed without crashing the app

**Out of Scope:**
- HTTP error interceptor integration in TicketApiClient (PH14-T02 — already handled separately)
- Status badge color coding (PH14-T04)
- Loading spinners for async operations (PH14-T05)
- Handling exceptions thrown outside the component lifecycle (e.g., background timers, hosted services)

## Implementation Steps

### Phase 1: Create GlobalErrorBoundary Component

- Step 1. Create a new file at `SimpleTicketSystem.Frontend/Components/GlobalErrorBoundary.razor`. Define a Razor component that inherits from `ErrorBoundary` and overrides `OnErrorAsync` to log the exception using `ILogger<GlobalErrorBoundary>`. This ensures every caught error is captured in telemetry (visible in Aspire Dashboard) while still rendering the custom error UI for the user.

```razor
@inherits ErrorBoundary
@inject ILogger<GlobalErrorBoundary> Logger

@if (CurrentException is null)
{
    @ChildContent
}
else if (ErrorContent is not null)
{
    @ErrorContent(CurrentException)
}

@code {
    protected override Task OnErrorAsync(Exception ex)
    {
        Logger.LogError(ex, "Unhandled exception caught by GlobalErrorBoundary");
        return Task.CompletedTask;
    }
}
```

The `@if` / `else if` block replicates the base `ErrorBoundary` rendering logic: when no error has occurred, render `ChildContent`; when an error occurs and `ErrorContent` is provided, render the custom error UI. The `OnErrorAsync` override adds structured logging so errors appear in OpenTelemetry traces captured by Aspire Dashboard.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Add Custom Error Content with Recovery Button

- Step 2. Inside the same `GlobalErrorBoundary.razor` file, add an `ErrorContent` template that provides a user-friendly error message using MudBlazor components. Include a "Recover" button that calls `errorBoundary?.Recover()` to clear the error state and re-render child content. Capture a reference to the error boundary with `@ref` so the recover button can invoke it.

```razor
@inherits ErrorBoundary
@inject ILogger<GlobalErrorBoundary> Logger

@if (CurrentException is null)
{
    @ChildContent
}
else if (ErrorContent is not null)
{
    @ErrorContent(CurrentException)
}

<ErrorContent Context="exception">
    <MudText Typo="Typo.h5" GutterBottom="true">An unexpected error occurred</MudText>
    <MudText Typo="Typo.body1" GutterBottom="true">@exception.Message</MudText>
    <MudButton Color="Color.Warning" Variant="Variant.Outlined" OnClick="@(_ => errorBoundary?.Recover())">
        Try Again
    </MudButton>
</ErrorContent>

@code {
    private ErrorBoundary? errorBoundary;

    protected override Task OnErrorAsync(Exception ex)
    {
        Logger.LogError(ex, "Unhandled exception caught by GlobalErrorBoundary");
        return Task.CompletedTask;
    }
}
```

The `ErrorContent` template receives the caught `Exception` as context. The "Try Again" button calls `Recover()` on the error boundary reference, which resets `CurrentException` to null and re-renders child content. This gives the user a chance to recover from transient errors without reloading the entire page.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Add Using Directive for GlobalErrorBoundary in _Imports.razor

- Step 3. Check `SimpleTicketSystem.Frontend/_Imports.razor` and add a using directive for the namespace containing `GlobalErrorBoundary` so that the component can be referenced by its short name (`<GlobalErrorBoundary>`) without fully qualified names in layout files. Add this line:

```razor
@using SimpleTicketSystem.Frontend.Components
```

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 4: Integrate GlobalErrorBoundary into MainLayout.razor

- Step 4. Open `SimpleTicketSystem.Frontend/Layout/MainLayout.razor` and wrap the existing `@Body` content inside `<GlobalErrorBoundary>`. Replace the current `<article class="content px-4">` block that contains `@Body` with an error boundary wrapper so that all routed page content is protected by the global error boundary.

```razor
@inherits LayoutComponentBase
<div class="page">
    <div class="sidebar">
        <NavMenu />
    </div>

    <main>
        <div class="top-row px-4">
            <a href="https://learn.microsoft.com/aspnet/core/" target="_blank">About</a>
        </div>

        <article class="content px-4">
            <GlobalErrorBoundary @ref="errorBoundary">
                @Body
            </GlobalErrorBoundary>
        </article>
    </main>
</div>

@code {
    private GlobalErrorBoundary? errorBoundary;

    protected override void OnParametersSet()
    {
        errorBoundary?.Recover();
    }
}
```

The `@ref` directive captures a reference to the `GlobalErrorBoundary` instance. In `OnParametersSet`, calling `errorBoundary?.Recover()` clears any stale error state when the user navigates to a new page, so that an error on one page does not persist and block rendering of subsequent pages. This follows Microsoft's recommended pattern for global error boundaries in layouts.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 5: Verify Build Compiles Cleanly

- Step 5. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that: (a) `GlobalErrorBoundary.razor` compiles with correct using directives for `Microsoft.AspNetCore.Components.Web` and `MudBlazor`, (b) `MainLayout.razor` resolves the `<GlobalErrorBoundary>` component reference, (c) the `@ref` directive on a custom component type works correctly, (d) `OnParametersSet` override compiles in the layout code block.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 6: Verify Error Boundary Catches Exceptions at Runtime

- Step 6. Create a temporary test page to verify error boundary behavior. Add a new file at `SimpleTicketSystem.Frontend/Pages/ErrorTest.razor` that throws an exception in its `OnInitialized` lifecycle method, simulating an unhandled component error:

```razor
@page "/error-test"

<h1>Error Test Page</h1>
<p>This page will throw an error to test the error boundary.</p>

@code {
    protected override void OnInitialized()
    {
        throw new InvalidOperationException("Test exception for error boundary verification");
    }
}
```

Start the AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/error-test` in the browser, and verify:

1. The page does NOT crash the entire application (no full-page white screen or JavaScript console crash)
2. A user-friendly error message is displayed with the text "An unexpected error occurred" followed by the exception message
3. A "Try Again" button is visible; clicking it should call `Recover()` and re-render the page (which will throw again, demonstrating the cycle)
4. Navigate away to `/` (Home page) — the Home page renders normally without any residual error state from the test page

After verification, delete `SimpleTicketSystem.Frontend/Pages/ErrorTest.razor`.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 7: Verify Error Logging Appears in Aspire Dashboard

- Step 7. With the AppHost running and after triggering an error via the test page (Step 6), open the Aspire Dashboard and navigate to the structured logs view. Search for log entries containing "Unhandled exception caught by GlobalErrorBoundary" to confirm that errors are captured in telemetry with full exception details including stack trace. This verifies that `OnErrorAsync` logging is functional and visible for debugging purposes.

- Relevant Skills: best-practices-aspnet-core-telemetry, setup-dotnet-project

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Components/GlobalErrorBoundary.razor` and confirm it: (a) inherits from `ErrorBoundary`, (b) overrides `OnErrorAsync` with logging via `ILogger<GlobalErrorBoundary>`, (c) renders custom error content with a "Try Again" button calling `Recover()`
- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Layout/MainLayout.razor` and confirm: (a) `<GlobalErrorBoundary>` wraps `@Body`, (b) `@ref="errorBoundary"` captures the component reference, (c) `OnParametersSet` calls `errorBoundary?.Recover()`
- Verification Step 4. Inspect `SimpleTicketSystem.Frontend/_Imports.razor` and confirm it contains `@using SimpleTicketSystem.Frontend.Components`
- Verification Step 5. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to a page that throws an exception, and verify: (a) error UI renders without crashing the app, (b) "Try Again" button resets error state, (c) navigating away clears error state automatically
- Verification Step 6. Check Aspire Dashboard structured logs for entries containing "Unhandled exception caught by GlobalErrorBoundary" confirming telemetry capture

## Depends On
PH14-T02 (Implement HTTP Error Interceptor in TicketApiClient — provides the HTTP-layer error handling; PH14-T03 adds component-level error boundary as a complementary safety net)

## References
- [Handle errors in ASP.NET Core Blazor apps - Microsoft Learn](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/handle-errors?view=aspnetcore-10.0#error-boundaries) — Official documentation for ErrorBoundary, custom error content, OnErrorAsync override, and Recover() pattern
- [Microsoft.AspNetCore.Components.Web.ErrorBoundary API Reference](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.components.web.errorboundary) — Full API reference including ChildContent, ErrorContent, CurrentException, and Recover method
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) — Toast notification expectations from the system specification (error boundary complements toast notifications for unhandled errors)
- [Implementation Plan Phase 14](implementation_plan.md#phase-14-blazor-frontend---error-handling-and-polish) — PH14-T03 is part of the error handling and polish phase
- Consideration: `Recover()` must NOT be called from rendering logic (e.g., `BuildRenderTree`). Calling it during render can cause an infinite loop where recovering re-renders a component that throws again. Only call `Recover()` in response to user gestures or lifecycle events like `OnParametersSet` triggered by navigation.
- Consideration: The error boundary only catches exceptions within the component rendering lifecycle. Exceptions thrown outside of this (e.g., background timers, hosted services) are NOT caught by ErrorBoundary and require separate handling mechanisms.
- Evaluation: A custom `GlobalErrorBoundary` component was chosen over using the built-in `<ErrorBoundary>` directly in MainLayout. The custom subclass adds logging via `OnErrorAsync` for telemetry visibility in Aspire Dashboard, and provides a consistent error UI with MudBlazor styling across all pages — ensuring uniform error presentation throughout the application.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, ErrorBoundary, ILogger, OpenTelemetry
