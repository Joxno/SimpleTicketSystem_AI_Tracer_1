# Implement Empty State Message on Overview Page

## Ticket ID
PH12-T08

## Ticket Title
Implement Empty State Message with Guidance to Create First Ticket When No Tickets Exist

## Description & Scope

Add an empty state message that displays when the ticket list returned by the API is empty (zero tickets). This replaces or overlays the MudTable display area on the Overview page (`Overview.razor`) with a visually distinct, helpful message explaining that no tickets exist yet and guiding the user to create their first ticket. The message should include a clear call-to-action button or link that navigates to the New Ticket page (to be built in Phase 13).

The empty state will use a `MudAlert` component with an informational variant, centered icon, and descriptive text. It conditionally replaces the table content when `_tickets.Count == 0`, ensuring a smooth transition between states as tickets are created or deleted.

**In Scope:**
- Add conditional rendering logic in `Overview.razor` to detect when `_tickets` is empty (after loading)
- Display a `MudAlert` component with an icon, title text, and descriptive guidance message
- Include a navigation link or button that directs the user to the New Ticket page route (`/new-ticket`)
- Ensure the empty state transitions smoothly back to the table view when tickets are loaded (e.g., after creation from another tab or via API)
- Style the alert with appropriate MudBlazor colors and sizing for visual prominence

**Out of Scope:**
- Status color coding / badges (PH14-T04)
- Toast notifications / snackbar service (PH14-T01)
- Loading spinners for async operations (PH14-T05)
- Global error boundary component (PH14-T03)
- Creating the New Ticket page itself (Phase 13) — this ticket only adds a navigation link to it

## Implementation Steps

### Phase 1: Add Empty State Conditional Rendering Logic in Overview.razor Code Block

- Step 1. In the existing `@code` block of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add a boolean property to track whether tickets have been loaded (to distinguish between "still loading" and "no tickets exist"). Insert this property alongside the existing `_tickets` field:

```csharp
private bool _hasLoaded = false;
```

Set `_hasLoaded = true` at the end of the `LoadTicketsAsync` method, after the ticket list is populated from the API. This ensures the empty state only renders after a successful load — not during initial page render before data arrives.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Add Empty State MudAlert Component in Overview.razor Markup

- Step 2. In `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add a conditional block that renders the empty state message when `_hasLoaded` is true and `_tickets.Count == 0`. Insert this block before or alongside the existing `<MudTable>` component, using an `@if` directive to toggle between table view and empty state:

```razor
@if (_hasLoaded && _tickets.Count == 0)
{
    <MudAlert Variant="Variant.Outlined" Color="Color.Info" Elevation="1" Class="ma-4 pa-6">
        <div class="d-flex flex-column align-center text-center ga-3">
            <MudIcon Icon="@Icons.Material.Filled.Inbox" Size="Size.Large" />
            <h3>No Tickets Yet</h3>
            <p class="text-body1">Get started by creating your first ticket to track implementation and validation steps.</p>
            <MudButton Variant="Variant.Outlined" Color="Color.Primary" Href="/new-ticket">Create First Ticket</MudButton>
        </div>
    </MudAlert>
}
else if (_hasLoaded)
{
    @* Existing MudTable content goes here *@
}
```

This renders a centered, visually distinct alert with: (a) an Inbox icon representing emptiness, (b) a clear heading ("No Tickets Yet"), (c) descriptive guidance text explaining the purpose of tickets, and (d) a primary action button linking to `/new-ticket`. The `MudAlert` uses `Variant.Outlined` for a clean, non-intrusive appearance with `Color.Info` for informational context. Flexbox utility classes (`d-flex`, `flex-column`, `align-center`, `text-center`, `ga-3`) center and space the content vertically.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Update LoadTicketsAsync to Set _hasLoaded Flag

- Step 3. In the existing `LoadTicketsAsync` method in `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add `_hasLoaded = true;` at the end of the successful data load path, after assigning the result to `_tickets`. Also set `_hasLoaded = true;` in any error handling path so that an API failure still transitions away from the "loading" state (the table will simply show zero rows). Example:

```csharp
protected override async Task OnInitializedAsync()
{
    try
    {
        _tickets = await _ticketApiClient.GetAllTicketsAsync(...);
        _hasLoaded = true;
    }
    catch
    {
        _tickets = new();
        _hasLoaded = true;
    }
}
```

This ensures the empty state or table renders after loading completes, regardless of success or failure. Without this flag, the page would show neither table nor empty message during initial render, creating a blank screen.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Verify Build Compiles Cleanly

- Step 4. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `Overview.razor` compiles correctly with: (a) the new `_hasLoaded` property in the code block, (b) conditional rendering blocks (`@if` / `else if`) using MudBlazor components (`MudAlert`, `MudIcon`, `MudButton`), (c) the `Icons.Material.Filled.Inbox` icon reference resolving correctly.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 5: Verify Runtime Rendering of Empty State

- Step 5. Start the AppHost and visually verify the empty state renders when no tickets exist. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then navigate to the Frontend Overview page URL (check Aspire Dashboard or console output for the assigned port) and verify with an empty database:

1. The MudAlert is displayed centered on the page with the Inbox icon, "No Tickets Yet" heading, guidance text, and "Create First Ticket" button
2. The MudTable does NOT render when no tickets exist — only the alert is visible
3. Clicking "Create First Ticket" navigates to `/new-ticket` (the route exists even if the page content is not yet built in Phase 13)
4. Create a ticket via Swagger (`/swagger`) then refresh the Overview page — verify the MudTable replaces the empty state alert and shows the newly created ticket
5. Delete all tickets via Swagger, then refresh — verify the empty state alert reappears

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to the Overview page with an empty database, and verify the MudAlert empty state message renders correctly with icon, text, and navigation button
- Verification Step 3. Create a ticket via Swagger (`/swagger`) and refresh the Overview page; confirm the table replaces the empty state alert
- Verification Step 4. Delete all tickets via Swagger and refresh; confirm the empty state alert reappears

## Depends On
PH12-T07 (Display Dependency Indicators in Table — establishes the current MudTable structure, `_tickets` field, `LoadTicketsAsync` method, and overall page layout in Overview.razor)

## References
- [MudBlazor Alert Documentation](https://mudblazor.com/components/alert) — MudAlert component reference for variant options, color theming, elevation, and close behavior
- [MudBlazor Icon Documentation](https://mudblazor.com/components/icon) — MudIcon component with Material Design icon library (`Icons.Material.Filled.Inbox`)
- [MudBlazor Button Documentation](https://mudblazor.com/components/button) — MudButton with `Href` property for navigation links
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) — Overview page design including empty state expectations
- [Implementation Plan Phase 12](implementation_plan.md#phase-12-blazor-frontend---overview-page) — PH12-T08 is the final ticket in the Overview page feature set
- Consideration: The `_hasLoaded` flag prevents a flash of empty content during initial render. Without it, the page would briefly show neither table nor alert before `OnInitializedAsync` completes, creating a jarring blank screen.
- Evaluation: `MudAlert` was chosen over `MudCard` for the empty state because Alert semantically communicates an informational message with built-in styling variants (Outlined, Filled, Plain). Card would require additional CSS for equivalent visual treatment and lacks the semantic "message" connotation that Alert provides.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components
