# Create Side Navigation Menu for Blazor Frontend

## Ticket ID
PH12-T02

## Ticket Title
Create Side Navigation Menu with Overview and New Ticket Links (Excluding Edit Ticket)

## Description & Scope

Replace the empty placeholder `NavMenu.razor` component in the Blazor WebAssembly frontend with a proper MudBlazor-based side navigation menu using `MudNavMenu` and `MudNavLink` components. The menu will provide links to the Overview page (`/`) and New Ticket page (`/new-ticket`), but explicitly exclude a direct link to the Edit Ticket page (`/tickets/{id}/edit`). Edit ticket access is intentionally deep-linked only from the ticket detail view, not exposed in the main navigation.

This side menu renders inside the `MainLayout.razor` sidebar area established by PH12-T01, providing consistent navigation across all pages.

**In Scope:**
- Replace the empty `<nav>` element in `NavMenu.razor` with a MudBlazor `MudNavMenu` component
- Add a `MudNavLink` for "Overview" pointing to `/` (home page) with an appropriate icon
- Add a `MudNavLink` for "New Ticket" pointing to `/new-ticket` with an appropriate icon
- Explicitly NOT include any link to the Edit Ticket route (`/tickets/{id}/edit`) in the menu
- Style the navigation menu using MudBlazor conventions (bordered, colored active state)
- Update `NavMenu.razor.css` if needed for sidebar sizing

**Out of Scope:**
- Creating the actual page content for Overview or New Ticket (PH12-T03, PH13-T01)
- Dynamic menu items based on user role or feature flags (no auth in this project per SDS design decision #1)
- Collapsible sub-menus or nested groups

## Implementation Steps

### Phase 1: Replace NavMenu.razor with MudBlazor Navigation Components

- Step 1. Update `SimpleTicketSystem.Frontend/Layout/NavMenu.razor` to replace the empty `<nav class="nav flex-column">` placeholder with a proper `MudNavMenu` component containing navigation links for Overview and New Ticket pages. Replace the entire file content:

```razor
<MudNavMenu Bordered="true" Color="Color.Primary">
    <MudNavLink Href="/" Icon="@Icons.Material.Filled.List">Overview</MudNavLink>
    <MudNavLink Href="/new-ticket" Icon="@Icons.Material.Filled.AddCircle">New Ticket</MudNavLink>
</MudNavMenu>
```

The `MudNavMenu` with `Bordered="true"` highlights the currently active navigation link with a colored border on the left side, providing visual feedback about which page the user is viewing. The `Color.Primary` setting uses the MudBlazor theme's primary color for the active state indicator. Each `MudNavLink` specifies an `Href` for routing and an icon from MudBlazor's built-in Material Icons library:
- `Icons.Material.Filled.List` — a list/table icon appropriate for the ticket overview page
- `Icons.Material.Filled.AddCircle` — an add/creation icon appropriate for creating new tickets

Note that no link to `/tickets/{id}/edit` is included. The Edit Ticket page is accessed only via deep linking from the ticket detail view, not through the main side navigation menu. This design choice keeps the top-level menu clean and prevents users from navigating to an edit form without first selecting a specific ticket.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Ensure Sidebar CSS Supports MudBlazor Navigation

- Step 2. Update `SimpleTicketSystem.Frontend/Layout/NavMenu.razor.css` to provide proper width and padding for the MudBlazor navigation menu. Replace the file content with styles that ensure the sidebar renders correctly alongside the main content area defined in `MainLayout.razor`:

```css
/* Sidebar container styling for NavMenu */
.sidebar {
    width: 240px;
    min-width: 240px;
    background-color: #f5f5f5;
    border-right: 1px solid #e0e0e0;
}

/* Ensure MudNavMenu fills the sidebar height */
.sidebar > :first-child {
    padding-top: 8px;
    padding-bottom: 8px;
}
```

The fixed width of `240px` provides enough space for icons and text labels in the navigation menu. The light gray background (`#f5f5f5`) visually separates the sidebar from the main content area. A subtle right border adds a clear visual boundary between the navigation panel and the page content.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Verify Build and Visual Rendering

- Step 3. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `NavMenu.razor` compiles correctly with MudBlazor components (`MudNavMenu`, `MudNavLink`) and that the icon references (`Icons.Material.Filled.List`, `Icons.Material.Filled.AddCircle`) resolve properly.

- Relevant Skills: setup-dotnet-project, csharp-code-style

- Step 4. Start the AppHost and visually verify the side navigation menu renders correctly. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then open a browser to the Frontend URL (check Aspire Dashboard for the assigned port) and verify:
1. The sidebar appears on the left with two navigation links: "Overview" and "New Ticket"
2. Each link has an icon displayed before the text label
3. Clicking "Overview" navigates to `/` (home page)
4. Clicking "New Ticket" navigates to `/new-ticket`
5. No link to Edit Ticket appears in the side menu — this is intentional and must be confirmed absent
6. The active link is highlighted with a bordered indicator when navigating between pages

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Layout/NavMenu.razor` — verify it uses `<MudNavMenu>` as root element, contains exactly two `<MudNavLink>` children (one with `Href="/"` for Overview, one with `Href="/new-ticket"` for New Ticket), and does NOT contain any link to `/tickets/{id}/edit`.

- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Layout/NavMenu.razor.css` — confirm it defines `.sidebar` styling with appropriate width (`240px`) and background color.

- Verification Step 4. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost`, open the Frontend in a browser, and visually confirm: (a) both navigation links render correctly with icons, (b) clicking each link navigates to the correct route, (c) no Edit Ticket link is present in the side menu.

## Depends On
PH12-T01 (Create Top Menu Bar Component — establishes the MainLayout structure where NavMenu renders inside the sidebar area)

## References
- [MudBlazor NavMenu](https://mudblazor.com/components/navmenu) — Official documentation for MudNavMenu component including bordered, color, and margin options
- [MudBlazer NavLink](https://mudblazor.com/components/NavLink) — Documentation for MudNavLink with Href routing, icons, and active state matching via `Match` property
- [MudBlazor Icons](https://mudblazor.com/getting-started/icons) — Built-in Material Icons library accessible via `Icons.Material.Filled.*` namespace
- Consideration: The Edit Ticket page is intentionally excluded from the side menu. Users reach it by navigating to a ticket detail view first, then clicking an edit action there. This prevents orphan navigation where a user lands on an edit form without context about which ticket they are editing.
- Evaluation: `MudNavMenu` with `Bordered="true"` is chosen over `Rounded="true"` because the bordered style provides a clearer active-state indicator in a sidebar context, and aligns better with standard application navigation patterns where the current page should be unambiguously highlighted.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, MudNavMenu, MudNavLink, Razor Components, ASP.NET Core
