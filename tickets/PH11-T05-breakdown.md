# Create AppStateService for State Management in Blazor WebAssembly Frontend

## Ticket ID
PH11-T05

## Ticket Title
Create AppStateService with URL Query Parameter Persistence for Filter and Search State Management

## Description & Scope

Define the `AppStateService` that centralizes application state (current filter, search term, selected ticket) and persists it to URL query parameters via `NavigationManager`. This enables deep linking — users can bookmark or share a URL that restores the exact view state (e.g., filtered by status "InProgress", searching for "login bug").

This builds on PH11-T04 (API base URL configuration) which ensures HTTP communication is working. The AppStateService will be consumed by all UI pages in Phase 12+ to provide consistent state across navigation, page refreshes, and direct deep-link access.

**In Scope:**
- Create `IAppStateService` interface defining the contract for state management
- Implement `AppStateService` with properties for filter status, search term, and selected ticket ID
- Persist state changes to URL query parameters using `NavigationManager`
- Parse initial state from URL query parameters on application startup
- Raise state change notifications so subscribed components re-render automatically
- Register the service in DI container (`Program.cs`) as singleton lifetime

**Out of Scope:**
- Creating UI pages that consume the AppStateService (Phase 12+) — this ticket only provides the infrastructure
- Local storage or session storage persistence — URL query params are sufficient for deep linking
- Authentication state management — no auth is in scope per SDS design decision #1

## Implementation Steps

### Phase 1: Create AppStateService Interface and Model

- Step 1. Create `SimpleTicketSystem.Frontend/Services/AppState.cs` to define the data model that represents the current application view state. This class holds filter status, search term, and selected ticket ID as plain properties:

```csharp
namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Represents the current application view state persisted to URL query parameters.
/// </summary>
public sealed class AppState
{
    /// <summary>
    /// Filter by ticket status (e.g., "Draft", "InProgress", "Completed"). Null means no filter.
    /// </summary>
    public string? StatusFilter { get; set; }

    /// <summary>
    /// Search term for substring matching across Name and Description fields. Empty/null means no search.
    /// </summary>
    public string? SearchTerm { get; set; }

    /// <summary>
    /// ID of the currently selected ticket for detail/edit views. Null when viewing overview.
    /// </summary>
    public int? SelectedTicketId { get; set; }
}
```

This class is intentionally simple — it mirrors the query parameters that will be encoded in the URL (`?status=X&search=Y&ticketId=Z`). Using a plain class (not a record) allows mutable updates during state transitions. The properties are nullable to represent "no filter" / "no selection" states cleanly.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. Create `SimpleTicketSystem.Frontend/Services/IAppStateService.cs` to define the interface contract for state management. This interface exposes the current state, methods to update individual fields, and an event for change notification:

```csharp
using System;

namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Service that manages application view state and persists it to URL query parameters.
/// </summary>
public interface IAppStateService
{
    /// <summary>
    /// Current application state snapshot. Do not mutate directly — use the setter methods below.
    /// </summary>
    AppState State { get; }

    /// <summary>
    /// Event raised whenever state changes, allowing components to re-render.
    /// </summary>
    event Action? OnStateChange;

    /// <summary>
    /// Set the status filter. Pass null to clear the filter.
    /// </summary>
    void SetStatusFilter(string? status);

    /// <summary>
    /// Set the search term. Pass null or empty string to clear the search.
    /// </summary>
    void SetSearchTerm(string? searchTerm);

    /// <summary>
    /// Set the selected ticket ID for detail/edit views. Pass null to deselect (return to overview).
    /// </summary>
    void SetSelectedTicketId(int? ticketId);

    /// <summary>
    /// Initialize state from current URL query parameters. Call once at application startup.
    /// </summary>
    Task InitializeFromUrlAsync();
}
```

The interface provides a clean contract: read-only access to the state snapshot, individual setter methods (not bulk updates) for granular control, and an event-based notification mechanism. The `Action` event type is preferred over `EventHandler<T>` in Blazor for simplicity — components subscribe with `service.OnStateChange += StateHasChanged`.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Implement AppStateService

- Step 3. Create `SimpleTicketSystem.Frontend/Services/AppStateService.cs` to implement the full state management logic. This service uses `NavigationManager` to read and write URL query parameters, maintaining a single source of truth for application state:

```csharp
using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Query;

namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Manages application view state and persists it to URL query parameters via NavigationManager.
/// </summary>
public sealed class AppStateService : IAppStateService
{
    private readonly NavigationManager _navigationManager;
    private readonly AppState _state = new();

    public AppState State => _state;

    public event Action? OnStateChange;

    public AppStateService(NavigationManager navigationManager)
    {
        _navigationManager = navigationManager;
    }

    public async Task InitializeFromUrlAsync()
    {
        await _navigationManager.InitializeAsync();

        var uri = new Uri(_navigationManager.Uri);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);

        _state.StatusFilter = query["status"] ?? null;
        _state.SearchTerm = string.IsNullOrWhiteSpace(query["search"]) ? null : query["search"];
        _state.SelectedTicketId = int.TryParse(query["ticketId"], out var id) ? id : (int?)null;

        OnStateChange?.Invoke();
    }

    public void SetStatusFilter(string? status)
    {
        _state.StatusFilter = status;
        UpdateUrlParameters();
    }

    public void SetSearchTerm(string? searchTerm)
    {
        _state.SearchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm;
        UpdateUrlParameters();
    }

    public void SetSelectedTicketId(int? ticketId)
    {
        _state.SelectedTicketId = ticketId;
        UpdateUrlParameters();
    }

    private void UpdateUrlParameters()
    {
        var baseUri = new Uri(_navigationManager.Uri, UriKind.Absolute);
        var queryCollection = System.Web.HttpUtility.ParseQueryString(baseUri.Query);

        if (!string.IsNullOrEmpty(_state.StatusFilter))
            queryCollection["status"] = _state.StatusFilter;
        else
            queryCollection.Remove("status");

        if (!string.IsNullOrEmpty(_state.SearchTerm))
            queryCollection["search"] = _state.SearchTerm;
        else
            queryCollection.Remove("search");

        if (_state.SelectedTicketId.HasValue)
            queryCollection["ticketId"] = _state.SelectedTicketId.Value.ToString();
        else
            queryCollection.Remove("ticketId");

        var newUri = baseUri.GetLeftPart(UriPartial.Path);
        newUri += queryCollection.ToString().StartsWith("?") ? queryCollection : "?" + queryCollection;

        _navigationManager.NavigateTo(newUri, forceLoad: false);
        OnStateChange?.Invoke();
    }
}
```

Key design decisions:
- **Singleton lifetime:** State must be shared across all components — singleton ensures a single state instance.
- **`InitializeFromUrlAsync()`:** Called once at startup to parse existing query params, enabling deep link restoration on direct navigation or page refresh.
- **`UpdateUrlParameters()`:** After each state change, rebuild the URL with updated query string and call `NavigateTo(..., forceLoad: false)` for a soft navigation that updates the address bar without full page reload.
- **Event notification:** Components subscribe to `OnStateChange` and call `StateHasChanged()` in the handler, ensuring reactive UI updates when state changes from any component.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 3: Register AppStateService in DI Container

- Step 4. Update `SimpleTicketSystem.Frontend/Program.cs` to register the AppStateService as a singleton and call `InitializeFromUrlAsync()` after the host is built but before it starts running. Add these lines after existing service registrations:

```csharp
// Register AppStateService as singleton (shared state across all components)
t_Builder.Services.AddSingleton<IAppStateService, AppStateService>();
```

Then, after `Build()` and before `RunAsync()`, initialize the state from URL:

```csharp
var t_Host = await t_Builder.Build();

// Initialize application state from URL query parameters for deep linking support
var t_AppState = t_Host.Services.GetRequiredService<IAppStateService>();
await t_AppState.InitializeFromUrlAsync();

await t_Host.RunAsync();
```

This ensures that when the user navigates directly to a URL like `/?status=InProgress&search=login`, the AppStateService parses these parameters on startup and makes them available to all components. The call to `InitializeFromUrlAsync()` must happen after `Build()` (so DI is ready) but before `RunAsync()` (so state is loaded before any component renders).

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style, troubleshooting-blazor-wasm

### Phase 4: Verify State Management Works

- Step 5. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects, especially `SimpleTicketSystem.Frontend`. Check that `AppStateService.cs` compiles cleanly with no missing using directives for `NavigationManager`, `HttpUtility`, etc.

- Relevant Skills: setup-dotnet-project

- Step 6. Start the AppHost and verify deep linking works end-to-end. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then perform these manual verification steps in a browser:
1. Navigate to `http://localhost:<port>` — confirm no errors on startup; URL should be clean (no query params)
2. Navigate to `http://localhost:<port>?status=Draft&search=test` — verify the URL is preserved and AppStateService parses these parameters (check via browser console or add a temporary debug component that displays `_AppState.State`)
3. Refresh the page — confirm state survives refresh (query params are re-parsed from URL)

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Services/AppStateService.cs` — verify it implements `IAppStateService`, uses `NavigationManager` for URL manipulation, and calls `OnStateChange?.Invoke()` after each state mutation.

- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Program.cs` — confirm `AddSingleton<IAppStateService, AppStateService>()` is present and `InitializeFromUrlAsync()` is called between `Build()` and `RunAsync()`.

- Verification Step 4. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost`, navigate to the Blazor app URL with query parameters (e.g., `?status=Draft&search=test`), and verify that state is correctly parsed from the URL on initial load.

- Verification Step 5. Refresh the browser page after navigating with query params — confirm state survives the refresh by checking the URL still contains the same query parameters.

## Depends On
PH11-T04 (API Base URL Configuration — ensures HttpClient and configuration system are working before adding state management)

## References
- [NavigationManager in Blazor](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/?view=aspnetcore-10.0#url-navigation-with-navigationmanager) — Official docs for NavigationManager API including NavigateTo, ToAbsoluteUri, and query string handling
- [Blazor WebAssembly configuration](https://learn.microsoft.com/aspnet/core/blazor/host-and-deploy/webassembly/?view=aspnetcore-10.0#configuration) — Configuration system in Blazor WASM including environment variable injection
- Consideration: Using `HttpUtility.ParseQueryString` requires a using directive for `System.Web` which is available in .NET 10 but may need explicit reference on some TFMs — verify it compiles without additional packages
- Evaluation: Event-based notification (`Action OnStateChange`) is preferred over `IEventBus` or MediatR for this simple use case — no external dependency needed, and the pattern is idiomatic Blazor. An alternative would be `BehaviorSubject` from ReactiveExtensions, but that adds an unnecessary package for a single-state broadcast scenario.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, NavigationManager, DI Singleton Pattern, URL Query Parameters, Deep Linking
