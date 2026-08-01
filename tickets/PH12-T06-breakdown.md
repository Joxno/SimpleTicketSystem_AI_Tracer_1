# Add Search Bar with Debounced Input to Overview Page

## Ticket ID
PH12-T06

## Ticket Title
Add Search Bar with Debounced Input to Overview.razor That Calls API with Debounced Requests and Updates Table Dynamically

## Description & Scope

Add a search input control to the Overview page (`Overview.razor`) that allows users to search tickets by name and description using case-insensitive substring matching. The search will use a MudBlazor `MudTextField` component bound to the `AppStateService` (from PH11-T05) for URL query parameter persistence — enabling deep linking so that search state survives page refreshes and can be bookmarked or shared.

To prevent excessive API calls while the user types, the search will use a debouncing mechanism with a configurable delay (default 300ms). When the user stops typing for the debounce period, an API call via `ITicketApiClient.GetAllAsync(search: ...)` is triggered to fetch filtered results, which updates the MudTable display created in PH12-T04. The search term is encoded as `?search=X` in the URL query string by the AppStateService.

**In Scope:**
- Add a `MudTextField` component above the ticket table in `Overview.razor` for text-based searching
- Implement debouncing logic using `System.Threading.Timer` or `PeriodicTimer` with a 300ms delay to throttle API calls during typing
- Bind the search term to `AppStateService.State.SearchTerm` property
- Call `AppStateService.SetSearchTerm()` on input change to persist state to URL and trigger re-render
- Re-fetch ticket data from API when debounced search fires by calling `TicketApiClient.GetAllAsync(search: ...)` with the current search term
- Wire up AppStateService's `OnStateChange` event so the page re-renders when search state changes externally (e.g., deep link navigation)
- Initialize the search field from URL query params on page load via AppStateService
- Support combined filtering: both status filter (`?status=X`) and search term (`?search=Y`) can be active simultaneously, calling `GetAllAsync(status: ..., search: ...)` with both parameters
- Clear button (icon button) to reset the search field and re-fetch unfiltered data

**Out of Scope:**
- Status color coding / badges (PH14-T04)
- Displaying dependency indicators in table (PH12-T07)
- Implementing empty state message with guidance text (PH12-T08)
- Loading spinners for async operations (PH14-T05 — reuse existing `_loading` flag from PH12-T04)

## Implementation Steps

### Phase 1: Add Debounce Helper Class

- Step 1. Create a new file `SimpleTicketSystem.Frontend/Services/DebounceHelper.cs` that provides a reusable debouncing utility for throttling rapid function calls:

```csharp
namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Utility to debounce rapid function invocations, delaying execution until the caller stops invoking within the specified interval.
/// </summary>
public sealed class DebounceHelper : IDisposable
{
    private readonly int _delayMilliseconds;
    private Timer? _timer;
    private bool _disposed;

    public DebounceHelper(int delayMilliseconds = 300)
    {
        _delayMilliseconds = delayMilliseconds;
    }

    public void Invoke(Action action)
    {
        _timer?.Dispose();
        _timer = new Timer(_ => action(), null, _delayMilliseconds, Timeout.Infinite);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _timer?.Dispose();
            _disposed = true;
        }
    }
}
```

The `DebounceHelper` class wraps a `System.Threading.Timer` that delays execution of the provided action until no new invocations occur within `_delayMilliseconds`. Each call to `Invoke()` cancels the previous timer and starts a fresh one, effectively debouncing rapid calls. The 300ms default is a standard UX value that feels responsive without flooding the API with requests. The class implements `IDisposable` for proper cleanup in Blazor component lifecycle.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Add Search State and Debounce Logic to Overview.razor Code Block

- Step 2. In the existing `@code` block of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add search-related state fields, a debounce helper instance, and methods for handling search input changes:

```csharp
@code {
    private List<SummaryTicketDto> _tickets = new();
    private bool _loading = true;
    private string? _selectedStatus;
    private string _searchTerm = string.Empty;
    private readonly DebounceHelper _debouncer = new(delayMilliseconds: 300);

    // Valid statuses matching backend configuration (appsettings.json TicketWorkflow.ValidStatuses)
    private static readonly string[] StatusOptions = { "Draft", "Ready", "InProgress", "Completed" };

    protected override async Task OnInitializedAsync()
    {
        // Subscribe to state change events so page re-renders when filter changes externally (e.g. deep link)
        AppStateService.OnStateChange += StateHasChanged;

        // Restore filter and search state from URL query params
        _selectedStatus = AppStateService.State.StatusFilter;
        _searchTerm = AppStateService.State.SearchTerm ?? string.Empty;

        await LoadTicketsAsync();
    }

    private async Task LoadTicketsAsync()
    {
        _loading = true;
        try
        {
            _tickets = await TicketApiClient.GetAllAsync(status: _selectedStatus, search: _searchTerm);
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task OnStatusChanged(string? newStatus)
    {
        _selectedStatus = newStatus;
        AppStateService.SetStatusFilter(newStatus);
        await LoadTicketsAsync();
    }

    private void OnSearchInputChanged(string newValue)
    {
        _searchTerm = newValue;
        AppStateService.SetSearchTerm(newValue);

        // Debounce the API call - only execute after user stops typing for 300ms
        _debouncer.Invoke(async () => await LoadTicketsAsync());
    }

    private async Task OnSearchClear()
    {
        _searchTerm = string.Empty;
        AppStateService.SetSearchTerm(null);
        await LoadTicketsAsync();
    }

    [ExcludeFromCodeCoverage]
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AppStateService.OnStateChange -= StateHasChanged;
            _debouncer.Dispose();
        }
        base.Dispose(disposing);
    }
}
```

The `_searchTerm` field holds the current search text. `OnInitializedAsync` restores both status filter and search term from URL query params via AppStateService (from PH11-T05). The `LoadTicketsAsync` method now passes both `status` and `search` parameters to the API call, supporting combined filtering. The `OnSearchInputChanged` handler updates local state, persists to URL via AppStateService, then uses `_debouncer.Invoke()` to delay the actual API call by 300ms — preventing excessive requests while typing. The `OnSearchClear` method resets search and immediately re-fetches data (no debounce needed for explicit clear action). The `Dispose` override cleans up both the event subscription and the timer from DebounceHelper, preventing memory leaks in Blazor WebAssembly.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 3: Add Search Bar Markup to Overview.razor

- Step 3. Insert the search bar control alongside the status filter dropdown above the `<MudTable>` in `SimpleTicketSystem.Frontend/Pages/Overview.razor`. Update the existing filter row (from PH12-T05) to include both controls side by side using a nested grid or flex layout:

```razor
<MudContainer MaxWidth="MaxWidth.Full" Fluid="true">
    <MudGrid>
        <!-- Filter Row: Status dropdown + Search bar -->
        <MudItem xs="12">
            <MudGrid>
                <MudItem xs="12" sm="4">
                    <MudText Typo="Typo.subtitle1" GinnerBottom="true">Filter by Status:</MudText>
                    <MudSelect @bind-SelectedValue="_selectedStatus"
                               T="string?"
                               OnChange="@OnStatusChanged"
                               Style="min-width: 200px;">
                        <MudSelectItem T="string?" Value="null">All</MudSelectItem>
                        @foreach (var status in StatusOptions)
                        {
                            <MudSelectItem T="string?" Value="@status">@status</MudSelectItem>
                        }
                    </MudSelect>
                </MudItem>

                <MudItem xs="12" sm="8">
                    <MudText Typo="Typo.subtitle1" GinnerBottom="true">Search Tickets:</MudText>
                    <MudTextField @bind-Value="_searchTerm"
                                  OnBlur="@(() => OnSearchInputChanged(_searchTerm))"
                                  Adornment="Adornment.Start"
                                  AdornmentIcon="@Icons.Material.Filled.Search"
                                  Placeholder="Search by name or description..."
                                  Clearable="true"
                                  OnClear="@OnSearchClear" />
                </MudItem>
            </MudGrid>
        </MudItem>

        <!-- Ticket Table Row -->
        <MudItem xs="12">
            <MudTable Items="@_tickets" Hover="true" Breakpoint="Breakpoint.Sm" Loading="@_loading">
                <!-- ... existing table content from PH12-T04 ... -->
            </MudTable>
        </MudItem>
    </MudGrid>
</MudContainer>
```

The search bar uses `MudTextField` configured with:
- `@bind-Value="_searchTerm"` for two-way data binding to the local state field
- `OnBlur="@(() => OnSearchInputChanged(_searchTerm))"` — triggers debounced API call when the user leaves the input field (blur event). This provides immediate feedback without requiring a separate search button. The debounce also applies here, so rapid tabbing between fields is still throttled.
- `Adornment="Adornment.Start"` with `AdornmentIcon` showing a magnifying glass icon for visual clarity
- `Placeholder` text guiding the user on what to search
- `Clearable="true"` adds an X button that calls `OnSearchClear()` to reset the field and re-fetch unfiltered data

The filter controls are arranged in a nested `<MudGrid>` with status dropdown taking 4 columns (`sm="4"`) and search bar taking 8 columns (`sm="8"`), providing appropriate visual weight. On mobile (`xs` breakpoint), both stack vertically for readability.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Update TicketApiClient.GetAllAsync to Accept Search Parameter

- Step 4. Update `TicketApiClient.GetAllAsync()` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs` to accept an optional `search` parameter alongside the existing `status` parameter for combined filtering:

```csharp
public async Task<List<SummaryTicketDto>> GetAllAsync(string? status = null, string? search = null)
{
    var builder = new System.Net.Http.QueryStringBuilder();
    if (!string.IsNullOrWhiteSpace(status))
    {
        builder.Add("status", status);
    }
    if (!string.IsNullOrWhiteSpace(search))
    {
        builder.Add("search", search);
    }

    var query = builder.ToString();
    var url = $"/api/tickets{query}";
    return await Http.GetFromJsonAsync<SummaryTicketDto[]>(url) ?? new();
}
```

This ensures the API call includes both `?status=X&search=Y` as query parameters when both filters are active, matching the backend endpoint defined in PH7-T03 (`GET /api/tickets?status=...&search=...`). The `QueryStringBuilder` (or manual construction with `Uri.EscapeDataString()`) prevents injection of malformed characters. When a parameter is null or whitespace-only, it is omitted from the query string entirely.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 5: Verify Build Compiles Cleanly

- Step 5. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `Overview.razor` compiles correctly with: (a) the new `MudTextField` component rendering without errors, (b) the `DebounceHelper` class accessible from the code block, (c) the updated `GetAllAsync(status:, search:)` method signature matching the call site in `LoadTicketsAsync`, (d) event handler signatures (`OnSearchInputChanged`, `OnSearchClear`) matching MudBlazor component expectations.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 6: Verify Runtime Behavior and Debounce Functionality

- Step 6. Start the AppHost and verify the search bar works correctly with debouncing and URL persistence. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then open a browser to the Frontend URL (check Aspire Dashboard for the assigned port) and navigate to `/`. Verify:

1. A "Search Tickets:" label appears alongside the status filter with a text input field showing a search icon adornment
2. The placeholder text reads "Search by name or description..."
3. Typing in the search field does NOT immediately trigger API calls (verify via browser DevTools Network tab — no requests during active typing)
4. After stopping typing for ~300ms, an API call fires to `/api/tickets?search=...` and the table updates with matching results
5. The URL updates to include `?search=X` (e.g., `http://localhost:5001/?search=test`)
6. Refreshing the page restores the previously entered search term from the URL query parameter and applies that filter on load
7. Manually editing the URL to add `?search=Draft` and pressing Enter applies that search on load
8. The clear button (X icon) resets the field and re-fetches all tickets without filtering
9. Combined filtering works: selecting a status AND entering a search term calls `/api/tickets?status=InProgress&search=test`
10. Case-insensitive matching works: searching "test" matches tickets with names like "Test Ticket" or descriptions containing "testing"
11. No JavaScript errors or Blazor rendering exceptions appear in the browser console

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Services/DebounceHelper.cs` — verify it contains: (a) a `Timer`-based debouncing mechanism with configurable delay, (b) `Invoke(Action)` method that cancels previous timer and starts a new one, (c) `IDisposable` implementation for cleanup.

- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Pages/Overview.razor` — verify it contains: (a) `_searchTerm` state field, (b) `_debouncer` instance with 300ms delay, (c) `OnSearchInputChanged` method using `_debouncer.Invoke()`, (d) `MudTextField` component with search adornment icon, placeholder text, and clearable option.

- Verification Step 4. Inspect `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs` — verify `GetAllAsync()` accepts both `status` and `search` optional parameters and constructs query string correctly including URL encoding.

- Verification Step 5. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost`, open the Frontend at `/`, and visually confirm: (a) search bar renders alongside status filter, (b) typing does not trigger immediate API calls (debounce works), (c) table updates after debounce delay, (d) URL includes `?search=X` parameter, (e) page refresh restores search term from URL, (f) clear button resets search and re-fetches data, (g) combined status + search filtering produces correct results.

## Depends On
PH12-T05 (Add Status Filter Dropdown — establishes the filter row structure in `Overview.razor` with AppStateService integration for URL persistence), PH11-T05 (Create AppStateService for State Management — provides `SetSearchTerm()` and `State.SearchTerm` property for URL query parameter encoding)

## References
- [MudBlazor TextField](https://mudblazor.com/components/text-field) — Documentation for MudTextField with Adornment, Clearable, and binding options
- [MudBlazor Icons](https://mudblazor.com/features/icons) — Available Material Design icons including `Icons.Material.Filled.Search`
- [Blazor Event Handling](https://learn.microsoft.com/aspnet/core/blazor/event-handling) — Official docs for event handlers, `OnBlur`, and component events
- Consideration: The debounce delay of 300ms is a balance between responsiveness and API load. Users perceive < 200ms as instant, but that would generate too many requests during fast typing. 300ms feels responsive while limiting calls to ~1 per word typed. This value can be tuned in the `DebounceHelper` constructor if needed.
- Consideration: The search triggers on `OnBlur` rather than every keystroke (`ValueChanged`) because blur provides a natural "done typing" signal. Combined with debounce, this ensures API calls only fire when the user pauses or leaves the field, not during intermediate typing states.
- Evaluation: A dedicated `DebounceHelper` class is preferred over inline `Task.Delay` in the event handler because it properly manages timer lifecycle (cancelling previous timers), supports disposal in Blazor component teardown, and can be reused across multiple components if needed in the future.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, MudTextField, DebounceHelper, ITicketApiClient, AppStateService, System.Threading.Timer, ASP.NET Core
