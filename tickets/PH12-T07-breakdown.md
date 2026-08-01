# Display Dependency Indicators in Ticket Table on Overview Page

## Ticket ID
PH12-T07

## Ticket Title
Display Visual Dependency Indicators (Icons with Tooltips) in the MudTable Row for Tickets That Have Dependencies or Are Depended Upon

## Description & Scope

Add a new "Dependencies" column to the ticket table in `Overview.razor` that shows visual indicators when a ticket has outgoing dependencies (depends on other tickets) or incoming dependencies (other tickets depend on it). The `SummaryTicketDto` returned by the API includes a `DependsOnIds` property — a list of ticket IDs this ticket depends on. By comparing all loaded tickets, we can also determine which tickets are depended upon by others.

Two distinct indicators will be shown per row:
- **Outgoing dependency icon** (e.g., link chain / arrow): displayed when `DependsOnIds` is non-empty, meaning this ticket requires other tickets to complete first
- **Incoming dependency icon** (e.g., group / dependents symbol): displayed when at least one other ticket lists this ticket's ID in its `DependsOnIds`, meaning other tickets are blocked by this one

Each indicator will be wrapped in a `<MudTooltip>` that shows the specific ticket IDs on hover, providing detailed context without cluttering the table view. This enables users to quickly identify dependency relationships at a glance.

**In Scope:**
- Add a new "Dependencies" column header (`<MudTh>`) to the existing MudTable in `Overview.razor`
- Add a corresponding `<MudTd>` cell in the `<RowTemplate>` that renders dependency indicator icons conditionally
- Compute outgoing dependencies from `context.DependsOnIds.Count > 0`
- Compute incoming dependencies by scanning all loaded tickets for references to the current ticket's ID
- Use MudBlazor `<MudIcon>` or inline SVG icons wrapped in `<MudTooltip>` for hover details
- Show tooltip text listing specific dependency IDs (e.g., "Depends on: #3, #7" and "Required by: #1, #5")
- Style icons with distinct colors to differentiate outgoing vs incoming dependencies

**Out of Scope:**
- Status color coding / badges (PH14-T04)
- Implementing empty state message with guidance text (PH12-T08)
- Loading spinners for async operations (PH14-T05)
- Click-to-navigate to edit page via row click
- Backend changes — this ticket uses existing `DependsOnIds` from `SummaryTicketDto`

## Implementation Steps

### Phase 1: Add Dependency Indicator Helper Methods to Overview.razor Code Block

- Step 1. In the existing `@code` block of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add helper methods to compute dependency relationships from the loaded ticket data. Insert these methods after the existing `LoadTicketsAsync` method:

```csharp
/// <summary>
/// Checks if any other ticket depends on the given ticket ID (incoming dependency).
/// </summary>
private bool HasIncomingDependencies(int ticketId)
{
    return _tickets.Any(t => t.Id != ticketId && t.DependsOnIds.Contains(ticketId));
}

/// <summary>
/// Gets the list of ticket IDs that depend on the given ticket (who is blocked by this ticket).
/// </summary>
private List<int> GetDependentTicketIds(int ticketId)
{
    return _tickets.Where(t => t.Id != ticketId && t.DependsOnIds.Contains(ticketId)).Select(t => t.Id).ToList();
}

/// <summary>
/// Gets the list of ticket IDs that this ticket depends on (outgoing dependencies).
/// </summary>
private List<int> GetOutgoingDependencyIds(SummaryTicketDto ticket)
{
    return ticket.DependsOnIds;
}
```

These helper methods scan the locally loaded `_tickets` collection to determine dependency relationships. `HasIncomingDependencies` checks if any other ticket references the given ID in its `DependsOnIds`. `GetDependentTicketIds` returns the specific IDs of tickets blocked by this one, used for tooltip text. `GetOutgoingDependencyIds` simply returns the ticket's own `DependsOnIds` list. These methods operate on client-side data already loaded from the API — no additional API calls are needed.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Add Dependencies Column Header to MudTable

- Step 2. In `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add a new `<MudTh>` element for the "Dependencies" column inside the existing `<HeaderContent>` block of the `<MudTable>`. Insert it after the Description header:

```razor
<HeaderContent>
    <MudTh Style="width: 60px;">Id</MudTh>
    <MudTh Style="width: 120px;">Status</MudTh>
    <MudTh>Name</MudTh>
    <MudTh>Description</MudTh>
    <MudTh Style="width: 100px; text-align: center;">Dependencies</MudTh>
</HeaderContent>
```

The new header column is fixed-width (100px) with centered text to accommodate the icon indicators. This width provides enough space for two icons side by side while keeping the table compact.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Add Dependency Indicator Icons in Row Template

- Step 3. In `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add a new `<MudTd>` cell inside the existing `<RowTemplate>` block that renders conditional dependency indicator icons wrapped in tooltips. Insert it after the Description cell:

```razor
<MudTd DataLabel="Dependencies" Style="text-align: center;">
    @if (context.DependsOnIds.Count > 0)
    {
        var outgoingIds = GetOutgoingDependencyIds(context);
        <MudTooltip Text="@($"Depends on: #{string.Join(", #", outgoingIds)}")" Placement="Placement.Top">
            <MudIcon Icon="@Icons.Material.Filled.Link" Color="Color.Warning" Size="Size.Small" />
        </MudTooltip>
    }

    @if (HasIncomingDependencies(context.Id))
    {
        var dependentIds = GetDependentTicketIds(context.Id);
        <MudTooltip Text="@($"Required by: #{string.Join(", #", dependentIds)}")" Placement="Placement.Top">
            <MudIcon Icon="@Icons.Material.Filled.GroupWork" Color="Color.Info" Size="Size.Small" />
        </MudTooltip>
    }
</MudTd>
```

This cell renders two conditional icons:
- **Outgoing dependency** (Link icon, Warning color): Shown when the ticket has `DependsOnIds` — meaning it depends on other tickets. The tooltip lists which tickets this one depends on.
- **Incoming dependency** (GroupWork icon, Info color): Shown when other tickets depend on this one. The tooltip lists which tickets are blocked by this ticket.

Both icons use `Size.Small` to keep the table compact and `Placement.Top` for tooltips so they don't overlap with adjacent rows. The cell content is center-aligned for visual consistency.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Verify Build Compiles Cleanly

- Step 4. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `Overview.razor` compiles correctly with: (a) the new helper methods in the code block, (b) MudBlazor components (`MudIcon`, `MudTooltip`) rendering without errors, (c) the `Icons.Material.Filled.Link` and `Icons.Material.Filled.GroupWork` icon references resolving correctly.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 5: Verify Runtime Rendering and Dependency Indicators

- Step 5. Start the AppHost and visually verify dependency indicators render correctly in the Overview table. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then navigate to the Frontend URL (check Aspire Dashboard or console output for the assigned port) and verify:

1. The "Dependencies" column header appears as the rightmost column in the table
2. Tickets with `DependsOnIds` show a yellow/orange Link icon — hover to see tooltip listing dependency IDs
3. Tickets that are depended upon by others show a blue GroupWork icon — hover to see tooltip listing dependent ticket IDs
4. Tickets with no dependencies (neither outgoing nor incoming) show an empty cell
5. Tickets with both types of dependencies show both icons side by side
6. Create test tickets via the API (using Swagger at `/swagger`) with various dependency configurations and confirm indicators update correctly after refreshing the page

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost` and navigate to the Frontend Overview page; verify the Dependencies column renders with correct icons for tickets having dependencies
- Verification Step 3. Create test tickets via Swagger (`/swagger`) with known dependency configurations (e.g., Ticket A depends on B, C depends on A) and confirm both outgoing and incoming indicators display correctly with accurate tooltip content
- Verification Step 4. Verify that tooltips show correct ticket IDs by hovering over each icon and comparing against the created test data

## Depends On
PH12-T06 (Search Bar with Debounced Input — establishes the current state of Overview.razor including the MudTable structure, AppStateService integration, and code block organization)

## References
- [MudBlazor Table Documentation](https://mudblazor.com/components/table) — MudTable component reference for column definitions, row templates, and header content
- [MudBlazor Tooltip Documentation](https://mudblazor.com/components/tooltip) — MudTooltip usage for hover-based detail display with placement options
- [MudBlazor Icon Documentation](https://mudblazor.com/components/icon) — MudIcon component with Material Design icon library (`Icons.Material.Filled.*`)
- [SDS Section 3 - Service Layer](system_design_specification.md#3-building-blocks) — TicketDependency entity and junction table design for many-to-many dependency relationships
- [Implementation Plan Phase 12](implementation_plan.md#phase-12-blazor-frontend---overview-page) — PH12-T07 is part of the Overview page feature set in Phase 12
- Consideration: Dependency computation is done client-side from loaded data. If the ticket list grows large, scanning `_tickets` for each row becomes O(n²). For the expected scale (< 100 concurrent users per SDS), this is acceptable. A future optimization could pre-compute a lookup dictionary in `LoadTicketsAsync`.
- Evaluation: Two-icon approach (outgoing + incoming) was chosen over a single combined indicator because it provides clearer semantic distinction — users can immediately see if a ticket blocks others or is blocked by others, which are different operational concerns.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components
