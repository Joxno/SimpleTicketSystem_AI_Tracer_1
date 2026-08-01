# Add Dependency Selection Dropdown

## Ticket ID
PH13-T04

## Ticket Title
Add Dependency Selection Dropdown to NewTicket.razor for Choosing Existing Ticket Dependencies

## Description & Scope

Replace the dependency selection placeholder alert in `NewTicket.razor` (created in PH13-T01) with a functional multi-select dropdown that loads existing tickets from the API and allows the user to select which tickets this new ticket depends on. The dropdown will use MudBlazor's `MudSelect` component with `MultiSelection="true"` to present all current tickets as selectable options, displaying each ticket's ID and name for easy identification.

On page load (via `OnParametersSetAsync`), the component will call the API's GET /api/tickets endpoint to fetch the list of existing summary tickets. These are then rendered as `MudSelectItem` entries inside the dropdown. The user can select zero or more dependency tickets, and the selected ticket IDs are stored in `_model.DependsOnIds` (a `List<int>`), which will be sent to the API during form submission in PH13-T05.

**In Scope:**
- Replace the placeholder `<MudAlert>` for dependencies with a `MudSelect` multi-select dropdown component
- Add an async method to load existing tickets from the API (GET /api/tickets) on page initialization
- Render each ticket as a `MudSelectItem` showing "ID - Name" format in the dropdown
- Bind selected dependency IDs to `_model.DependsOnIds` via two-way binding (`@bind-SelectedValues`)
- Exclude the current ticket being edited from the dropdown (not applicable for create, but prepare for future edit page reuse)
- Handle API errors gracefully with a fallback message if tickets cannot be loaded

**Out of Scope:**
- Form submission / API call to create the ticket (PH13-T05)
- Toast notifications for load failures (PH14-T01)
- Circular dependency detection UI feedback — that happens server-side in PH6-T05
- EditTicket page integration (PH13-T06 through PH13-T08)

## Implementation Steps

### Phase 1: Add Ticket Loading Logic to NewTicket.razor Code Block

- Step 1. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add a private field to hold the list of existing tickets loaded from the API for populating the dependency dropdown. Use the `SummaryTicketDto` type returned by GET /api/tickets, or define a local equivalent if the DTO is not shared with the frontend project.

```csharp
    // List of all existing tickets for dependency selection
    private List<SummaryTicket> _availableTickets = new();
    private bool _ticketsLoaded = false;
    private string? _loadError = null;
```

Define a local `SummaryTicket` class that matches the API's `SummaryTicketDto` shape (Id, Status, Name, Description). This avoids adding a project reference to the API DTOs and keeps the frontend model independent.

```csharp
    public class SummaryTicket
    {
        public int Id { get; set; }
        public string? Status { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add an async method `LoadAvailableTicketsAsync()` that calls the API endpoint GET /api/tickets to fetch all existing tickets. Use the `HttpClient` injected via DI (configured in PH11-T04) with `GetFromJsonAsync<List<SummaryTicket>>("/api/tickets")`. Store the result in `_availableTickets`, set `_ticketsLoaded = true`, and catch exceptions setting `_loadError` for display.

```csharp
    private async Task LoadAvailableTicketsAsync()
    {
        try
        {
            _availableTickets = await Http.GetFromJsonAsync<List<SummaryTicket>>("/api/tickets") ?? new();
            _ticketsLoaded = true;
        }
        catch (Exception ex)
        {
            _loadError = $"Failed to load tickets: {ex.Message}";
            _ticketsLoaded = false;
        }
    }
```

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend, setup-blazor-wasm-project

- Step 3. Override `OnParametersSetAsync` in the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` to call `LoadAvailableTicketsAsync()` on page initialization. This ensures tickets are loaded before the form is displayed, so the dropdown is populated when the user sees it.

```csharp
    protected override async Task OnParametersSetAsync()
    {
        await LoadAvailableTicketsAsync();
    }
```

Using `OnParametersSetAsync` (rather than `OnInitializedAsync`) ensures tickets are reloaded if the page is navigated to again without a full reload, keeping the list current.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Replace Placeholder with MudSelect Multi-Select Dropdown in Markup

- Step 4. In the markup section of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, locate the placeholder `<MudAlert>` for dependencies (added in PH13-T01, Step 5) and replace it with a `MudSelect` component configured for multi-selection. The select should bind to `_model.DependsOnIds` using `@bind-SelectedValues`. Set `MultiSelection="true"` to enable checkbox-based selection of multiple tickets. Use `T="int"` since dependency IDs are integers.

```razor
            <MudItem xs="12">
                <MudDivider />
                <MudText Typo="Typo.h6" Class="mt-4 mb-2">Dependencies</MudText>
                @if (!_ticketsLoaded && _loadError != null)
                {
                    <MudAlert Severity="Severity.Error" Variant="Variant.Filled">
                        @_loadError
                    </MudAlert>
                }
                @else if (_availableTickets.Count == 0)
                {
                    <MudText Color="Color.Info">No existing tickets to depend on.</MudText>
                }
                else
                {
                    <MudSelect T="int" MultiSelection="true"
                               @bind-SelectedValues="_model.DependsOnIds"
                               Label="Select ticket dependencies"
                               HelperText="Tickets that must be completed before this one">
                        @foreach (var ticket in _availableTickets)
                        {
                            <MudSelectItem T="int" Value="@ticket.Id">
                                @( $"{ticket.Id} - {ticket.Name}" )
                            </MudSelectItem>
                        }
                    </MudSelect>
                }
            </MudItem>
```

The dropdown displays each ticket as "ID - Name" for clear identification. The conditional rendering handles three states: (a) load error, (b) no tickets exist yet, and (c) normal operation with selectable options. The `@bind-SelectedValues` directive keeps `_model.DependsOnIds` in sync with user selections automatically.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Add Loading Indicator During Ticket Fetch

- Step 5. In the markup of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add a loading state between the "Dependencies" heading and the dropdown content that shows while tickets are being fetched. Use a `MudProgressLinear` component or a simple `<MudText>` with a spinner icon to indicate data is loading.

```razor
                @if (!_ticketsLoaded && _loadError == null)
                {
                    <MudText Color="Color.Info">
                        <MudIcon Icon="@Icons.Filled.HourglassEmpty" Class="mr-1" />
                        Loading existing tickets...
                    </MudText>
                }
```

Add this condition before the `@if (!_ticketsLoaded && _loadError != null)` block, so the rendering order is: (1) loading indicator while fetching, (2) error message on failure, (3) empty state if no tickets, (4) dropdown with options.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Verify Build Compiles Cleanly

- Step 6. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `NewTicket.razor` compiles correctly with: (a) the new `SummaryTicket` class in the `@code` block, (b) the `LoadAvailableTicketsAsync` method using `HttpClient`, (c) the `OnParametersSetAsync` override, (d) the `MudSelect` component with `MultiSelection="true"` and `T="int"`, (e) the conditional rendering blocks for loading/error/empty/data states.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 5: Verify Dropdown Renders and Populates at Runtime

- Step 7. Start the AppHost and navigate to `/new-ticket` to visually verify the dependency dropdown renders correctly and populates with existing tickets. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to the Frontend URL followed by `/new-ticket`. Verify:

1. The Dependencies section shows a loading indicator briefly, then transitions to the dropdown
2. If no tickets exist in the database, display "No existing tickets to depend on." message
3. Create at least one ticket via Swagger or API directly (POST /api/tickets), then refresh `/new-ticket` and verify it appears in the dropdown as "ID - Name"
4. Click the dropdown to open it; each option should have a checkbox for multi-selection
5. Select one or more tickets and verify they appear as chips/tags in the select display area
6. Deselect a ticket and verify it is removed from the selection
7. The selected IDs are reflected in `_model.DependsOnIds` (visible via browser dev tools console if needed)

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/new-ticket`, and verify the Dependencies section shows a functional multi-select dropdown populated with existing tickets from the API
- Verification Step 3. Create a ticket via the API (POST /api/tickets), then refresh `/new-ticket` and confirm the new ticket appears in the dependency dropdown as "ID - Name"
- Verification Step 4. Select multiple tickets in the dropdown and verify they are stored in `_model.DependsOnIds`; deselect one and verify it is removed from the list
- Verification Step 5. Inspect `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` and confirm: (a) `SummaryTicket` class exists, (b) `LoadAvailableTicketsAsync` method calls GET /api/tickets, (c) `OnParametersSetAsync` triggers ticket loading, (d) `MudSelect` with `MultiSelection="true"` is present in the Dependencies section

## Depends On
PH13-T03 (Add Dynamic Step Input Sections — completes step input management; this ticket adds the dependency dropdown to the same form), PH11-T04 (Configure HttpClient with API base URL — required for making API calls from the frontend)

## References
- [MudBlazor Select Documentation](https://mudblazor.com/components/select) — MudSelect component reference including multi-selection mode, `@bind-SelectedValues`, and `MudSelectItem` usage patterns
- [MudBlazor Multi-Select Example](https://mudblazor.com/components/select#multi-select) — Reference example for checkbox-based multi-selection with chips display
- [Blazor OnParametersSetAsync Lifecycle](https://learn.microsoft.com/aspnet/core/blazor/lifecycle) — Understanding when to load data in Blazor component lifecycle; `OnParametersSetAsync` re-runs on navigation, unlike `OnInitializedAsync`
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) — Dependency selection requirements from the system specification
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T04 is part of the ticket CRUD pages feature set
- Consideration: The `SummaryTicket` class is defined locally in NewTicket.razor rather than importing from the API project. This avoids a direct project reference between Frontend and Api, maintaining loose coupling. The frontend should communicate with the backend only through HTTP, not shared assemblies.
- Evaluation: `MudSelect` with `MultiSelection="true"` was chosen over a custom checkbox list because it provides built-in multi-selection UX including chips display for selected items, keyboard navigation, and clear visual feedback — all without additional implementation effort. The `T="int"` generic parameter matches the integer ticket IDs used throughout the API contract.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, HttpClient, JSON Serialization
