# Add Status Filter Dropdown to Overview Page with URL State Persistence

## Ticket ID
PH12-T05

## Ticket Title
Add Status Filter Dropdown to Overview.razor That Sets Query Param `?status=X` and Triggers API Call on Change

## Description & Scope

Add a status filter dropdown control to the Overview page (`Overview.razor`) that allows users to filter tickets by their current status (e.g., Draft, Ready, InProgress, Completed). The filter will use a MudBlazor `MudSelect` component bound to the `AppStateService` (from PH11-T05) for URL query parameter persistence — enabling deep linking so that filtering state survives page refreshes and can be bookmarked or shared.

When the user selects a status, the dropdown triggers an API call via `ITicketApiClient.GetAllAsync(status: ...)` to fetch filtered results, which updates the MudTable display created in PH12-T04. The selected filter value is encoded as `?status=X` in the URL query string by the AppStateService.

**In Scope:**
- Add a `MudSelect<string?>` component above the ticket table in `Overview.razor` for status filtering
- Populate dropdown options from configured valid statuses (Draft, Ready, InProgress, Completed) plus an "All" option to clear the filter
- Bind the selected value to `AppStateService.State.StatusFilter` property
- Call `AppStateService.SetStatusFilter()` on selection change to persist state to URL and trigger re-render
- Re-fetch ticket data from API when status changes by calling `TicketApiClient.GetAllAsync(status: ...)`
- Wire up AppStateService's `OnStateChange` event so the page re-renders when filter state changes externally (e.g., deep link navigation)
- Initialize the dropdown selection from URL query params on page load via AppStateService

**Out of Scope:**
- Adding search bar with debounced input (PH12-T06)
- Displaying dependency indicators in table (PH12-T07)
- Implementing empty state message with guidance text (PH12-T08)
- Status color coding / badges (PH14-T04)

## Implementation Steps

### Phase 1: Add AppStateService Injection and Using Directive to Overview.razor

- Step 1. Add a `@using` directive for the services namespace at the top of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, alongside existing directives:

```razor
@page "/"
@using SimpleTicketSystem.Frontend.Services
@inject Services.ITicketApiClient TicketApiClient
@inject Services.IAppStateService AppStateService
```

This injects the `IAppStateService` created in PH11-T05, enabling URL-based state persistence for the status filter. The service will encode/decode the `?status=X` query parameter automatically.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Add Status Filter State and Event Handling to Code Block

- Step 2. In the existing `@code` block of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add a list of valid status options for the dropdown and a method to handle status changes:

```csharp
@code {
    private List<SummaryTicketDto> _tickets = new();
    private bool _loading = true;
    private string? _selectedStatus;

    // Valid statuses matching backend configuration (appsettings.json TicketWorkflow.ValidStatuses)
    private static readonly string[] StatusOptions = { "Draft", "Ready", "InProgress", "Completed" };

    protected override async Task OnInitializedAsync()
    {
        // Subscribe to state change events so page re-renders when filter changes externally (e.g., deep link)
        AppStateService.OnStateChange += StateHasChanged;

        // Restore filter state from URL query params
        _selectedStatus = AppStateService.State.StatusFilter;

        await LoadTicketsAsync();
    }

    private async Task LoadTicketsAsync()
    {
        _loading = true;
        try
        {
            _tickets = await TicketApiClient.GetAllAsync(status: _selectedStatus);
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

    [ExcludeFromCodeCoverage]
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            AppStateService.OnStateChange -= StateHasChanged;
        }
        base.Dispose(disposing);
    }
}
```

The `_selectedStatus` field holds the currently selected filter value. `OnInitializedAsync` subscribes to AppStateService change notifications and restores the initial filter from URL query params (set by PH11-T05). The `LoadTicketsAsync` method fetches tickets filtered by the current status, passing null when no filter is active. The `OnStatusChanged` handler updates local state, persists to URL via AppStateService, then re-fetches data. The `Dispose` override prevents memory leaks from the event subscription — critical in Blazor WebAssembly where components may be disposed without garbage collection.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 3: Add MudSelect Status Filter Dropdown to Markup

- Step 3. Insert the status filter dropdown above the `<MudTable>` in `SimpleTicketSystem.Frontend/Pages/Overview.razor`, inside the existing `<MudContainer>` / `<MudGrid>` structure but before the table's `<MudItem>`. Add a new row in the grid for the filter control:

```razor
<MudContainer MaxWidth="MaxWidth.Full" Fluid="true">
    <MudGrid>
        <!-- Status Filter Row -->
        <MudItem xs="12">
            <MudText Typo="Typo.subtitle1" GutterBottom="true">Filter by Status:</MudText>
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

        <!-- Ticket Table Row -->
        <MudItem xs="12">
            <MudTable Items="@_tickets" Hover="true" Breakpoint="Breakpoint.Sm" Loading="@_loading">
                <!-- ... existing table content from PH12-T04 ... -->
            </MudTable>
        </MudItem>
    </MudGrid>
</MudContainer>
```

The `MudSelect` is configured with:
- `@bind-TwoWayBinding` on `_selectedStatus` for two-way data binding to the local state field
- `T="string?"` specifying nullable string type to allow "All" (null) selection
- `OnChange="@OnStatusChanged"` to trigger API re-fetch when selection changes
- A label (`MudText`) above the dropdown for accessibility and clarity
- The first option is "All" with `Value="null"` which clears the filter and shows all tickets
- Remaining options are generated from `StatusOptions` array, matching backend configuration

The filter row occupies its own `<MudItem xs="12">` in the grid, placing it above the table. This keeps the control visible without scrolling and separates it visually from the data display area.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Update GetAllAsync Call to Pass Status Parameter

- Step 4. Verify that `TicketApiClient.GetAllAsync()` in `SimpleTicketSystem.Frontend/Services/TicketApiClient.cs` accepts an optional `status` parameter for filtering. If the method signature from PH11-T03 already includes this parameter (e.g., `GetAllAsync(string? status = null)`), no changes are needed. If not, update the method to include query string construction:

```csharp
public async Task<List<SummaryTicketDto>> GetAllAsync(string? status = null)
{
    var url = "/api/tickets";
    if (!string.IsNullOrWhiteSpace(status))
    {
        url += $"?status={Uri.EscapeDataString(status)}";
    }
    return await Http.GetFromJsonAsync<SummaryTicketDto[]>($"/api/tickets{(status != null ? $"?status={Uri.EscapeDataString(status)}" : "")}") ?? new();
}
```

This ensures the API call includes `?status=X` as a query parameter when filtering is active, matching the backend endpoint defined in PH7-T03 (`GET /api/tickets?status=...`). The `Uri.EscapeDataString()` call prevents injection of malformed characters. When status is null (no filter), the URL omits the query string entirely.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend

### Phase 5: Verify Build Compiles Cleanly

- Step 5. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `Overview.razor` compiles correctly with: (a) the new `@inject Services.IAppStateService AppStateService` directive resolving properly, (b) MudBlazor components (`MudSelect`, `MudSelectItem`) rendering without errors, (c) the `OnStatusChanged` method signature matching `MudSelect.OnChange` event expectations.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 6: Verify Runtime Behavior and URL Persistence

- Step 6. Start the AppHost and verify the status filter works correctly with URL persistence. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then open a browser to the Frontend URL (check Aspire Dashboard for the assigned port) and navigate to `/`. Verify:

1. A "Filter by Status:" label appears above the ticket table with a dropdown control
2. The dropdown shows options: All, Draft, Ready, InProgress, Completed
3. Selecting a status filters the table to show only tickets matching that status
4. Selecting "All" clears the filter and shows all tickets again
5. After selecting a status, the URL updates to include `?status=X` (e.g., `http://localhost:5001/?status=InProgress`)
6. Refreshing the page restores the previously selected filter from the URL query parameter
7. Manually editing the URL to add `?status=Draft` and pressing Enter applies that filter on load
8. The table data updates correctly after each status change (no stale data)
9. No JavaScript errors or Blazor rendering exceptions appear in the browser console

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Pages/Overview.razor` — verify it contains: (a) `@inject Services.IAppStateService AppStateService`, (b) a `_selectedStatus` field in the code block, (c) an `OnStatusChanged` method that calls both `AppStateService.SetStatusFilter()` and `LoadTicketsAsync()`, (d) a `<MudSelect>` component with "All" option plus status options from `StatusOptions` array.

- Verification Step 3. Inspect the MudSelect configuration — verify: (a) `T="string?"` for nullable type, (b) `@bind-SelectedValue="_selectedStatus"` for two-way binding, (c) `OnChange="@OnStatusChanged"` for change notification, (d) first `<MudSelectItem>` has `Value="null"` representing "All" / no filter.

- Verification Step 4. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost`, open the Frontend at `/`, and verify: (a) status dropdown renders above ticket table, (b) selecting a status filters table data correctly, (c) URL updates to include `?status=X` after selection, (d) page refresh restores filter from URL, (e) manual URL editing with `?status=Draft` applies the filter on load.

## Depends On
PH12-T04 (Implement Ticket Table Display — establishes the MudTable in Overview.razor where the filter will be placed above), PH11-T05 (Create AppStateService for State Management — provides URL query parameter persistence and state change events)

## References
- [MudBlazor Select](https://mudblazor.com/components/select) — Documentation for MudSelect with TwoWayBinding, OnChange, and MudSelectItem usage
- [MudBlazor Text](https://mudblazor.com/components/text) — Documentation for MudText used as filter label
- [Blazor Event Callback](https://learn.microsoft.com/aspnet/core/blazor/components/event-handling) — Official docs for event handling in Blazor components including `OnChange` patterns
- Consideration: The status options array (`StatusOptions`) is hardcoded to match the backend configuration from `appsettings.json`. In a future enhancement, these could be loaded dynamically from the API or shared configuration. For now, hardcoding is acceptable since status values are stable and defined in SDS section 10.3.
- Evaluation: MudSelect is chosen over a custom dropdown implementation because it provides built-in two-way binding, keyboard navigation, accessibility support, and theming consistency with other MudBlazor components. The `OnChange` event pattern (rather than `@bind-SelectedValue` alone) is used to intercept the change and trigger an API re-fetch in the same flow.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, MudSelect, AppStateService, ITicketApiClient, URL Query Parameters, ASP.NET Core
