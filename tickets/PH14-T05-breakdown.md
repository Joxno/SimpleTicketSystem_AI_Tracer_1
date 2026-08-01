# Add Loading States for Async Operations

## Ticket ID
PH14-T05

## Ticket Title
Add Loading Spinners and Disabled States for Async API Operations in Blazor Frontend Pages

## Description & Scope

Create a centralized loading state management service (`LoadingStateService`) that tracks the active/inactive status of async operations across the application. Integrate `MudProgressCircular` spinners into the Overview page to indicate data loading, and add disabled states with inline spinners to form submission buttons on NewTicket and EditTicket pages to prevent double-submission during API calls. This ensures users receive clear visual feedback during all asynchronous operations and cannot accidentally trigger duplicate requests.

**In Scope:**
- Create `LoadingStateService` in `SimpleTicketSystem.Frontend/Services/LoadingStateService.cs` with boolean flags per operation type (List, Search, Create, Update, Delete)
- Register `LoadingStateService` as a scoped service in `Program.cs`
- Add global using directive for Services namespace in `_Imports.razor` if not present
- Modify Overview page (`Home.razor`) to show `MudProgressCircular` spinner while ticket list is loading
- Modify NewTicket page (`NewTicket.razor`) to disable submit button and show inline spinner during form submission
- Modify EditTicket page (`EditTicket.razor`) to disable submit button and show inline spinner during form submission
- Verify build compiles cleanly and loading states render correctly at runtime

**Out of Scope:**
- Loading states for MCP tool calls (those are server-side)
- Skeleton placeholders for initial page load (using spinners instead per this ticket's scope)
- Custom CSS animation overrides beyond MudBlazor defaults
- Loading overlay for entire application shell (page-level only)

## Implementation Steps

### Phase 1: Create LoadingStateService

- Step 1. Create the Services directory at `SimpleTicketSystem.Frontend/Services/` if it does not already exist. Run from solution root:

```bash
mkdir SimpleTicketSystem.Frontend\Services
```

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

- Step 2. Create a new file at `SimpleTicketSystem.Frontend/Services/LoadingStateService.cs`. Define a scoped service that exposes boolean properties for each major async operation type. Each property uses a backing field with a setter that triggers `StateHasChanged` via an optional callback mechanism so consuming components re-render when loading state changes.

```csharp
namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Centralized service for tracking loading states of async operations across the application.
/// </summary>
public class LoadingStateService
{
    private bool _listLoading;
    private bool _searchLoading;
    private bool _createLoading;
    private bool _updateLoading;
    private bool _deleteLoading;

    /// <summary>
    /// True while the ticket list is being fetched from the API.
    /// </summary>
    public bool ListLoading
    {
        get => _listLoading;
        set
        {
            _listLoading = value;
            OnStateChanged();
        }
    }

    /// <summary>
    /// True while a search query is being executed.
    /// </summary>
    public bool SearchLoading
    {
        get => _searchLoading;
        set
        {
            _searchLoading = value;
            OnStateChanged();
        }
    }

    /// <summary>
    /// True while a new ticket is being created via API call.
    /// </summary>
    public bool CreateLoading
    {
        get => _createLoading;
        set
        {
            _createLoading = value;
            OnStateChanged();
        }
    }

    /// <summary>
    /// True while a ticket update is being submitted via API call.
    /// </summary>
    public bool UpdateLoading
    {
        get => _updateLoading;
        set
        {
            _updateLoading = value;
            OnStateChanged();
        }
    }

    /// <summary>
    /// True while a ticket deletion is being processed.
    /// </summary>
    public bool DeleteLoading
    {
        get => _deleteLoading;
        set
        {
            _deleteLoading = value;
            OnStateChanged();
        }
    }

    /// <summary>
    /// Event raised when any loading state changes, allowing subscribers to re-render.
    /// </summary>
    public event Action? StateChanged;

    private void OnStateChanged()
    {
        StateChanged?.Invoke();
    }
}
```

The service uses an `Action` event (`StateChanged`) rather than direct component references, keeping the service decoupled from specific Blazor components. Each property setter fires this event so that any subscribed component (e.g., Overview page) can call `StateHasChanged()` and update its UI reactively.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Register LoadingStateService in DI Container

- Step 3. Open `SimpleTicketSystem.Frontend/Program.cs` and add the scoped service registration for `LoadingStateService`. Insert this line after existing service registrations (after `AddMudServices()` or `AddScoped<NotificationHelper>()`) but before `await t_Builder.Build().RunAsync();`:

```csharp
t_Builder.Services.AddScoped<LoadingStateService>();
```

Use `AddScoped` lifetime so each Blazor component scope gets its own instance, ensuring loading state is isolated per navigation context.

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 3: Add Using Directive for Services Namespace in _Imports.razor

- Step 4. Open `SimpleTicketSystem.Frontend/_Imports.razor` and check whether `@using SimpleTicketSystem.Frontend.Services` is already present (from PH14-T01 NotificationHelper). If absent, add this line:

```razor
@using SimpleTicketSystem.Frontend.Services
```

This ensures that `LoadingStateService`, `NotificationHelper`, and future services in the same namespace are resolvable without fully qualified names in Razor component files.

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 4: Add Loading Spinner to Overview Page (Home.razor)

- Step 5. Open `SimpleTicketSystem.Frontend/Pages/Home.razor`. Inject the `LoadingStateService` at the top of the file and add a conditional `MudProgressCircular` spinner that displays when `ListLoading` is true. The spinner should be centered above the ticket table content, using `Indeterminate="true"` since we cannot predict exact API response time for progress percentage.

```razor
@page "/"
@inject LoadingStateService _loadingState

<PageTitle>Home</PageTitle>

@if (_loadingState.ListLoading)
{
    <MudText Align="Center">
        <MudProgressCircular Indeterminate="true" Color="Color.Primary" Size="Size.Large" />
        <MudText Typo="Typo.body1">Loading tickets...</MudText>
    </MudText>
}
else
{
    <!-- Existing ticket table content goes here -->
}
```

The `@if/@else` block conditionally renders either the loading spinner or the actual page content. When `_loadingState.ListLoading` becomes true, Blazor re-renders to show the spinner; when it becomes false (after API response), the else branch renders with ticket data. The `MudProgressCircular` uses `Indeterminate="true"` for a continuous animation without a progress value, and `Color.Primary` matches the application theme.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 5: Wire Loading State in TicketApiClient List Call

- Step 6. Open `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs` (created in PH11-T03). In the method that fetches the ticket list (e.g., `GetAllAsync` or similar), wrap the HTTP call with loading state toggles. Set `_loadingState.ListLoading = true` before the request and set it to `false` in a `finally` block to ensure the spinner is hidden even if the request fails.

```csharp
// Example pattern inside TicketApiClient.GetAllAsync():
_loadingState.ListLoading = true;
try
{
    var response = await _http.GetFromJsonAsync<SummaryTicketDto[]>("/api/tickets");
    return response ?? Array.Empty<SummaryTicketDto>();
}
finally
{
    _loadingState.ListLoading = false;
}
```

The `try/finally` pattern guarantees that the loading flag is reset regardless of success or failure, preventing a permanently stuck spinner. Inject `LoadingStateService` into `TicketApiClient` constructor alongside `HttpClient`.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 6: Wire Loading State for Search Operations in TicketApiClient

- Step 7. In the same file (`SimpleTicketSystem.Frontend/Services/TicketApiClient.cs`), apply the same loading state pattern to the search method (e.g., `SearchAsync`). Use `_loadingState.SearchLoading` instead of `ListLoading`, so that a search operation does not hide the existing ticket list while in progress.

```csharp
// Example pattern inside TicketApiClient.SearchAsync(string query):
_loadingState.SearchLoading = true;
try
{
    var response = await _http.GetFromJsonAsync<SummaryTicketDto[]>($"/api/tickets?search={Uri.EscapeDataString(query)}");
    return response ?? Array.Empty<SummaryTicketDto>();
}
finally
{
    _loadingState.SearchLoading = false;
}
```

Separating `ListLoading` and `SearchLoading` allows the Overview page to show a secondary spinner near the search bar without hiding the main ticket table content.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 7: Add Search Loading Indicator in Home.razor

- Step 8. In `SimpleTicketSystem.Frontend/Pages/Home.razor`, add a small inline spinner next to the search input field that shows when `_loadingState.SearchLoading` is true. Place this adjacent to the search bar so the user sees loading feedback directly where they initiated the action.

```razor
<MudTextField @bind-Value="_searchText" Label="Search tickets" OnBlur="OnSearchChanged">
    <ChildContent>
        @if (_loadingState.SearchLoading)
        {
            <MudProgressCircular Indeterminate="true" Size="Size.Small" Color="Color.Primary" />
        }
    </ChildContent>
</MudTextField>
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 8: Add Loading State to NewTicket Form Submission Button

- Step 9. Open `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` (created in PH13-T01). Inject `LoadingStateService` and modify the submit button to be disabled when `_loadingState.CreateLoading` is true, with an inline `MudProgressCircular` spinner shown inside the button during submission.

```razor
@page "/new-ticket"
@inject LoadingStateService _loadingState

<!-- ... form fields ... -->

<MudButton ButtonType="ButtonType.Submit" 
           Disabled="@_loadingState.CreateLoading || !_valid" 
           Color="Color.Primary">
    @if (_loadingState.CreateLoading)
    {
        <MudProgressCircular Indeterminate="true" Size="Size.Small" />
    }
    else
    {
        "Create Ticket"
    }
</MudButton>
```

The button uses `Disabled` binding to prevent clicks during submission. The `ChildContent` of the button conditionally shows either a spinner or the label text, providing clear visual feedback that the operation is in progress.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 9: Set CreateLoading Flag in NewTicket Submission Handler

- Step 10. In `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, modify the form submission handler method (e.g., `OnValidSubmit` or similar) to set `_loadingState.CreateLoading = true` before calling the API, and reset it to `false` in a `finally` block after navigation or error handling.

```csharp
private async Task OnValidSubmit()
{
    _loadingState.CreateLoading = true;
    try
    {
        var result = await _ticketApiClient.CreateAsync(_ticket);
        // Navigate on success
        _navigationManager.NavigateTo("/");
    }
    catch (Exception ex)
    {
        _notification.ShowError($"Failed to create ticket: {ex.Message}");
    }
    finally
    {
        _loadingState.CreateLoading = false;
    }
}
```

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 10: Add Loading State to EditTicket Form Submission Button

- Step 11. Open `SimpleTicketSystem.Frontend/Pages/EditTicket.razor` (created in PH13-T06). Apply the same pattern as NewTicket: inject `LoadingStateService`, disable the submit button when `_loadingState.UpdateLoading` is true, and show an inline spinner inside the button during submission.

```razor
@page "/tickets/{TicketId:int}/edit"
@inject LoadingStateService _loadingState

<!-- ... form fields with pre-filled data ... -->

<MudButton ButtonType="ButtonType.Submit" 
           Disabled="@_loadingState.UpdateLoading || !_valid" 
           Color="Color.Primary">
    @if (_loadingState.UpdateLoading)
    {
        <MudProgressCircular Indeterminate="true" Size="Size.Small" />
    }
    else
    {
        "Save Changes"
    }
</MudButton>
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 11: Set UpdateLoading Flag in EditTicket Submission Handler

- Step 12. In `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, modify the form submission handler to toggle `_loadingState.UpdateLoading` around the API call using the same try/finally pattern as NewTicket.

```csharp
private async Task OnValidSubmit()
{
    _loadingState.UpdateLoading = true;
    try
    {
        await _ticketApiClient.UpdateAsync(TicketId, _ticket);
        _navigationManager.NavigateTo("/");
    }
    catch (Exception ex)
    {
        _notification.ShowError($"Failed to update ticket: {ex.Message}");
    }
    finally
    {
        _loadingState.UpdateLoading = false;
    }
}
```

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 12: Add Loading State for Delete Operations in Overview Page

- Step 13. In `SimpleTicketSystem.Frontend/Pages/Home.razor`, add loading state tracking for delete operations. When a user confirms deletion (from the confirmation dialog created in PH13-T09), set `_loadingState.DeleteLoading = true` before calling the API, and reset it after the operation completes. Show a small spinner near the delete button row while deletion is in progress.

```csharp
private async Task DeleteTicket(int ticketId)
{
    _loadingState.DeleteLoading = true;
    try
    {
        await _ticketApiClient.DeleteAsync(ticketId);
        _notification.ShowSuccess("Ticket deleted successfully.");
        // Refresh list after deletion
        await LoadTickets();
    }
    catch (Exception ex)
    {
        _notification.ShowError($"Failed to delete ticket: {ex.Message}");
    }
    finally
    {
        _loadingState.DeleteLoading = false;
    }
}
```

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 13: Verify Build Compiles Cleanly

- Step 14. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that: (a) `LoadingStateService.cs` compiles with correct namespace and event syntax, (b) `Program.cs` has valid service registration for `LoadingStateService`, (c) `_Imports.razor` provides the services namespace import, (d) `Home.razor`, `NewTicket.razor`, and `EditTicket.razor` resolve `MudProgressCircular` from MudBlazor, (e) `TicketApiClient.cs` has `LoadingStateService` injected in constructor.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 14: Runtime Verification of Loading States

- Step 15. Start the AppHost via `dotnet run --project SimpleTicketSystem.AppHost` and navigate through each page to verify loading states render correctly:

1. **Overview page:** Navigate to `/`. The spinner should appear briefly while tickets load, then disappear when data arrives. If no tickets exist (empty state), the spinner should still show momentarily before transitioning to the empty state message.
2. **Search:** Type in the search bar and verify a small inline spinner appears next to the input during the debounced API call, then disappears with results.
3. **New Ticket page:** Navigate to `/new-ticket`, fill in required fields, and click "Create Ticket". The button should disable immediately, show a spinner, and re-enable after navigation or error toast.
4. **Edit Ticket page:** Create a ticket first if needed, then navigate to edit it. Click "Save Changes" and verify the same disable/spinner/re-enable behavior.
5. **Delete:** Trigger deletion from Overview and confirm the delete button is disabled during processing.

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Services/LoadingStateService.cs` and confirm it: (a) defines boolean properties for ListLoading, SearchLoading, CreateLoading, UpdateLoading, DeleteLoading, (b) each setter fires a `StateChanged` event, (c) uses proper namespace `SimpleTicketSystem.Frontend.Services`
- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Program.cs` and confirm it contains `t_Builder.Services.AddScoped<LoadingStateService>()`
- Verification Step 4. Inspect `SimpleTicketSystem.Frontend/_Imports.razor` and confirm it contains `@using SimpleTicketSystem.Frontend.Services`
- Verification Step 5. Inspect `SimpleTicketSystem.Frontend/Pages/Home.razor` and confirm: (a) `LoadingStateService` is injected, (b) conditional rendering shows `MudProgressCircular` when `_loadingState.ListLoading` is true, (c) search inline spinner appears when `_loadingState.SearchLoading` is true
- Verification Step 6. Inspect `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` and confirm: (a) submit button is disabled during creation (`_loadingState.CreateLoading`), (b) inline spinner replaces button text during submission, (c) try/finally pattern resets loading flag
- Verification Step 7. Inspect `SimpleTicketSystem.Frontend/Pages/EditTicket.razor` and confirm same patterns as NewTicket but using `_loadingState.UpdateLoading`
- Verification Step 8. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to each page, and visually verify: (a) loading spinner appears during data fetch on Overview, (b) form buttons disable and show spinner during submission, (c) UI re-enables after API response or error

## Depends On
PH14-T04 (Style Status Badges with Color Coding — completes prerequisite styling before adding loading overlays), PH13-T09 (Add Delete Confirmation Dialog — provides the delete flow that needs loading state), PH11-T03 (TicketApiClient created and available for injection)

## References
- [MudBlazor Progress Circular Documentation](https://mudblazor.com/components/progress) - Component used for indeterminate loading spinners with color, size, and rounded options
- [MudBlazor Button Disabled State](https://mudblazor.com/components/button) - Button `Disabled` parameter prevents clicks during async operations; child content supports conditional spinner rendering
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) - User experience expectations for loading feedback in the frontend specification
- [Implementation Plan Phase 14](implementation_plan.md#phase-14-blazor-frontend---error-handling-and-polish) - PH14-T05 is the final ticket in the error handling and polish phase
- Consideration: Using a centralized `LoadingStateService` rather than per-component boolean fields ensures consistent loading behavior across pages. The event-based notification pattern (`StateChanged`) avoids tight coupling between the service and consuming components, while still enabling reactive UI updates.
- Consideration: The try/finally pattern is critical for every async call that toggles a loading flag. Without `finally`, an unhandled exception could leave the spinner permanently visible, creating a "stuck" UI state that requires page refresh to recover.
- Evaluation: `MudProgressCircular` with `Indeterminate="true"` was chosen over `MudProgressLinear` because API call durations are unpredictable and cannot be meaningfully expressed as a percentage. Indeterminate spinners communicate "please wait" without implying false precision about progress. A full-page overlay (`MudOverlay`) was considered but rejected in favor of localized spinners, since page-level blocking would hide existing content during brief loading states and create a jarring user experience.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, MudProgressCircular, LoadingStateService
