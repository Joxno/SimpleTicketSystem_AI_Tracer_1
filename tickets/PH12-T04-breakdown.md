# Implement Ticket Table Display in Overview Page Using MudBlazor MudTable

## Ticket ID
PH12-T04

## Ticket Title
Implement Ticket Table Display in Overview.razor Using MudBlazor MudTable for SummaryTicket Data

## Description & Scope

Replace the placeholder content area in `Overview.razor` (created by PH12-T03) with a functional MudBlazor `MudTable<SummaryTicketDto>` that loads and displays ticket summary data from the backend API. The table will show columns for Id, Status, Name, and Description preview — providing the core data display functionality for the Overview page.

This ticket injects the `ITicketApiClient` service (from PH11-T03) into the Overview page, calls `GetAllAsync()` on initialization to fetch tickets, and binds the results to a MudTable with proper column definitions, hover effects, and responsive breakpoints.

**In Scope:**
- Inject `ITicketApiClient` into `Overview.razor` via `@inject` directive
- Add state field for ticket list (`List<SummaryTicketDto>`) and loading state (`bool _loading`)
- Implement `OnInitializedAsync` to call `TicketApiClient.GetAllAsync()` and populate the ticket list
- Replace placeholder content in `Overview.razor` with a `<MudTable Items="@Tickets">` component
- Define table header columns: Id, Status, Name, Description (preview)
- Define row template (`<RowTemplate>`) with `<MudTd>` cells for each column
- Add `Hover="true"` and `Breakpoint="Breakpoint.Sm"` for UX polish
- Add loading state display using `<LoadingContent>` showing a progress circular indicator
- Handle empty data gracefully (no tickets yet) via `<NoRecordsContent>`

**Out of Scope:**
- Adding status filter dropdown (PH12-T05)
- Adding search bar with debounced input (PH12-T06)
- Displaying dependency indicators in table (PH12-T07)
- Implementing empty state message with guidance text (PH12-T08 — this ticket only shows a basic "no records" message)
- Click-to-navigate to edit page (will be added later)
- Row styling based on status color coding (PH14-T04)

## Implementation Steps

### Phase 1: Add Service Injection and State Fields to Overview.razor

- Step 1. Add the `@inject` directive for `ITicketApiClient` at the top of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, below the existing `@page "/"` directive:

```razor
@page "/"
@inject Services.ITicketApiClient TicketApiClient
```

This injects the API client service created in PH11-T03, enabling the page to call backend endpoints for ticket data. The `Services.` prefix is needed since `ITicketApiClient` lives in the `SimpleTicketSystem.Frontend.Services` namespace.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. Add a `@code` block at the bottom of `SimpleTicketSystem.Frontend/Pages/Overview.razor` with state fields for ticket data and loading indicator:

```csharp
@code {
    private List<SummaryTicketDto> _tickets = new();
    private bool _loading = true;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _tickets = await TicketApiClient.GetAllAsync();
        }
        finally
        {
            _loading = false;
        }
    }
}
```

The `_tickets` list holds the fetched summary data. The `_loading` flag starts as `true` and is set to `false` after the API call completes (whether success or failure), ensuring the loading indicator disappears in all cases. The `try/finally` pattern guarantees `_loading = false` even if the API call throws an exception, preventing a permanently stuck loading state.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 2: Add Using Directive for DTO Types

- Step 3. Add a `@using` directive at the top of `SimpleTicketSystem.Frontend/Pages/Overview.razor` to import the frontend service namespace containing `SummaryTicketDto`:

```razor
@page "/"
@using SimpleTicketSystem.Frontend.Services
@inject Services.ITicketApiClient TicketApiClient
```

This ensures that `SummaryTicketDto` is available in the Razor markup without requiring a fully qualified type name. The DTO was created in PH11-T03 in the `Services/` directory under the `SimpleTicketSystem.Frontend.Services` namespace.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Replace Placeholder Content with MudTable Component

- Step 4. Replace the placeholder `<MudItem>` content inside the `<MudGrid>` in `SimpleTicketSystem.Frontend/Pages/Overview.razor` with a complete `<MudTable>` component. Update the markup section between `<MudGrid>` and `</MudGrid>` to:

```razor
<MudContainer MaxWidth="MaxWidth.Full" Fluid="true">
    <MudGrid>
        <MudItem xs="12">
            <MudTable Items="@_tickets" Hover="true" Breakpoint="Breakpoint.Sm" Loading="@_loading">
                <HeaderContent>
                    <MudTh Style="width: 60px;">Id</MudTh>
                    <MudTh Style="width: 120px;">Status</MudTh>
                    <MudTh>Name</MudTh>
                    <MudTh>Description</MudTh>
                </HeaderContent>
                <RowTemplate>
                    <MudTd DataLabel="Id">@context.Id</MudTd>
                    <MudTd DataLabel="Status">@context.Status</MudTd>
                    <MudTd DataLabel="Name">@context.Name</MudTd>
                    <MudTd DataLabel="Description" Style="max-width: 300px; overflow: hidden; text-overflow: ellipsis;">@context.Description</MudTd>
                </RowTemplate>
                <LoadingContent>
                    <ProgressCircular Indeterminate="true" Color="Color.Info" />
                </LoadingContent>
                <NoRecordsContent>
                    <MudText Typo="Typo.body2" Align="Align.Center" Style="padding: 32px; color: #9e9e9e;">
                        No tickets found. Create your first ticket to get started.
                    </MudText>
                </NoRecordsContent>
            </MudTable>
        </MudItem>
    </MudGrid>
</MudContainer>
```

The `MudTable` is configured with:
- `Items="@_tickets"` — binds the ticket list fetched in `OnInitializedAsync`
- `Hover="true"` — enables row hover highlighting for better UX
- `Breakpoint="Breakpoint.Sm"` — switches to card layout on small screens for responsive behavior
- `Loading="@_loading"` — shows `<LoadingContent>` while data is being fetched

The `<HeaderContent>` defines four columns: Id (narrow, 60px), Status (fixed width, 120px), Name (flexible), and Description (with max-width and text overflow ellipsis for long descriptions). The `<RowTemplate>` renders each ticket's data using `@context` which refers to the current `SummaryTicketDto` item.

The `<LoadingContent>` displays a circular progress indicator during API calls. The `<NoRecordsContent>` provides a basic message when the ticket list is empty — this will be enhanced in PH12-T08 with more detailed guidance.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Verify Build Compiles Cleanly

- Step 5. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `Overview.razor` compiles correctly with: (a) the `@inject` directive resolving `ITicketApiClient`, (b) the `SummaryTicketDto` type being accessible, (c) MudBlazor components (`MudTable`, `MudTh`, `MudTd`, `ProgressCircular`) rendering without errors.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 5: Verify Runtime Rendering and Data Display

- Step 6. Start the AppHost and visually verify the ticket table renders correctly with data in the Overview page. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then open a browser to the Frontend URL (check Aspire Dashboard for the assigned port) and navigate to `/`. Verify:

1. On initial load, a circular progress indicator (`ProgressCircular`) appears briefly while data loads
2. After loading completes, the table displays with four columns: Id, Status, Name, Description
3. If tickets exist in the database (from prior testing or seed data), they render as rows with correct data
4. If no tickets exist, the "No tickets found" message appears centered in the table body
5. Row hover effect works — hovering over a row highlights it
6. The top menu bar and side navigation remain visible (inherited from MainLayout)
7. No JavaScript errors or Blazor rendering exceptions appear in the browser console

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Pages/Overview.razor` — verify it contains: (a) `@inject Services.ITicketApiClient TicketApiClient`, (b) a `@code` block with `_tickets` list and `_loading` bool, (c) `OnInitializedAsync` that calls `TicketApiClient.GetAllAsync()`, (d) a `<MudTable>` component with `<HeaderContent>`, `<RowTemplate>`, `<LoadingContent>`, and `<NoRecordsContent>` sections.

- Verification Step 3. Inspect the four table columns in `<HeaderContent>` — verify they are: Id, Status, Name, Description, each with appropriate `Style` attributes for column widths.

- Verification Step 4. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost`, open the Frontend at `/`, and visually confirm: (a) loading indicator appears briefly on page load, (b) table renders with correct columns after data loads, (c) existing tickets display correctly in rows, (d) empty state message shows when no tickets exist, (e) hover effect works on table rows.

## Depends On
PH12-T03 (Create Overview Page Structure — establishes the `Overview.razor` page at route `/` with MudContainer/MudGrid layout), PH11-T03 (Create TicketApiClient Service — provides `ITicketApiClient.GetAllAsync()` method for fetching ticket data)

## References
- [MudBlazor Table](https://mudblazor.com/components/table) — Documentation for MudTable with Items, HeaderContent, RowTemplate, LoadingContent, and NoRecordsContent
- [MudBlazor ProgressCircular](https://mudblazor.com/components/progress) — Documentation for the circular progress indicator used in loading state
- [Blazor Lifecycle Methods](https://learn.microsoft.com/aspnet/core/blazor/lifecycle) — Official docs for `OnInitializedAsync` and component lifecycle
- Consideration: The Description column uses CSS `text-overflow: ellipsis` with a max-width to prevent long descriptions from breaking the table layout. This is a preview-only display; full description will be visible in the ticket detail view (EditTicket page).
- Evaluation: MudTable's `Items` property binding is chosen over `ServerData` for this use case because the total number of tickets is expected to be small (< 100 concurrent users per SDS constraints), making client-side rendering simpler and avoiding unnecessary server-side pagination complexity.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, MudTable, SummaryTicketDto, ITicketApiClient, ASP.NET Core
