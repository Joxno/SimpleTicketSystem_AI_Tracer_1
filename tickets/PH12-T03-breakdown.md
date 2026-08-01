# Create Overview Page Structure for Blazor Frontend

## Ticket ID
PH12-T03

## Ticket Title
Create Overview.razor Page Structure at Root Route `/` with Proper Layout Integration

## Description & Scope

Replace the placeholder `Home.razor` page (currently showing "Hello, world!") with a proper `Overview.razor` page that serves as the main landing page of the application at route `/`. This page will be rendered inside the existing `MainLayout.razor`, which already provides the top menu bar (`MudAppBar`) from PH12-T01 and the side navigation menu (`NavMenu`) from PH12-T02.

The Overview page is the primary entry point for users, providing a full-screen content area where ticket data will be displayed in subsequent tickets (PH12-T04 adds the table, PH12-T05 adds filtering, etc.). This ticket focuses on establishing the page structure, route configuration, and basic layout — not the data display logic itself.

**In Scope:**
- Create `Overview.razor` as a new Razor component at route `/` in the `Pages/` directory
- Remove or replace the existing `Home.razor` placeholder content with the Overview page
- Set the page title to "SimpleTicketSystem - Overview" using `<PageTitle>`
- Add a section header (`<h1>`) displaying "Ticket Overview" as the page title
- Create a MudBlazor `MudContainer` and `MudGrid` layout structure for responsive content placement
- Add a placeholder area where ticket data will be loaded (to be populated by PH12-T04)
- Ensure the page renders correctly within MainLayout (top bar + sidebar + main content)

**Out of Scope:**
- Implementing the ticket table display (PH12-T04)
- Adding status filter dropdown (PH12-T05)
- Adding search bar with debounced input (PH12-T06)
- Displaying dependency indicators (PH12-T07)
- Implementing empty state message (PH12-T08)
- Calling the backend API or injecting `TicketApiClient` (will be done in PH12-T04)

## Implementation Steps

### Phase 1: Create Overview.razor Page Component

- Step 1. Create file `SimpleTicketSystem.Frontend/Pages/Overview.razor` with the page directive for route `/`, a proper page title, and a MudBlazor-based layout structure. This replaces the functionality of `Home.razor` which currently occupies the root route:

```razor
@page "/"

<PageTitle>SimpleTicketSystem - Overview</PageTitle>

<h1>Ticket Overview</h1>

<MudContainer MaxWidth="MaxWidth.Full" Fluid="true">
    <MudGrid>
        <!-- Ticket table and controls will be added here in subsequent tickets -->
        <MudItem xs="12">
            <MudText Typo="Typo.body1" Style="color: #9e9e9e; padding: 32px;">
                Ticket data will appear here once loaded.
            </MudText>
        </MudItem>
    </MudGrid>
</MudContainer>
```

The `@page "/"` directive registers this component as the root route handler, replacing `Home.razor`. The `<PageTitle>` sets the browser tab title for SEO and usability. A section header (`<h1>Ticket Overview</h1>`) provides clear page context above the content area. The `MudContainer` with `Fluid="true"` spans the full available width of the main content area provided by MainLayout. Inside, a `MudGrid` establishes a responsive grid layout that will host the ticket table (PH12-T04), filter controls (PH12-T05), and search bar (PH12-T06). The placeholder text in `<MudItem>` provides visual feedback during development before data loading is implemented.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Remove or Replace Home.razor Placeholder

- Step 2. Update `SimpleTicketSystem.Frontend/Pages/Home.razor` to remove the route directive and placeholder content, since `Overview.razor` now handles the `/` route. The file can be kept as a fallback that redirects or shows a simple message, but it should no longer claim the root route:

```razor
<PageTitle>Home</PageTitle>

<MudText Typo="Typo.body1">Welcome to SimpleTicketSystem.</MudText>
```

Remove the `@page "/"` directive from this file so that `Overview.razor` becomes the sole handler for the root route. Keeping the file (without a route) avoids potential issues if any existing code references `Home.razor`, while ensuring no routing conflict occurs. The Blazor router will match routes based on `@page` directives, and having two components claim `/` would cause ambiguity.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Verify Build Compiles Cleanly

- Step 3. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `Overview.razor` compiles correctly with MudBlazor components (`MudContainer`, `MudGrid`, `MudItem`, `MudText`) and that the route `/` is unambiguously handled by `Overview.razor` (not `Home.razor`).

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 4: Verify Runtime Rendering

- Step 4. Start the AppHost and visually verify the Overview page renders correctly within the MainLayout structure. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then open a browser to the Frontend URL (check Aspire Dashboard for the assigned port) and navigate to `/`. Verify:
1. The top menu bar (MudAppBar with "SimpleTicketSystem" title) renders at the top — inherited from MainLayout via PH12-T01
2. The side navigation menu renders on the left — inherited from MainLayout via PH12-T02
3. The main content area shows "Ticket Overview" as an `<h1>` heading
4. Below the heading, a placeholder message ("Ticket data will appear here once loaded.") is visible in muted gray text
5. The page title in the browser tab reads "SimpleTicketSystem - Overview"
6. No layout glitches — the content area fills the available space between the sidebar and right edge

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Pages/Overview.razor` — verify it has `@page "/"`, uses `<PageTitle>` with "SimpleTicketSystem - Overview", contains an `<h1>Ticket Overview</h1>` heading, and includes a `MudContainer` / `MudGrid` layout structure with placeholder content.

- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Pages/Home.razor` — confirm the `@page "/"` directive has been removed so it no longer conflicts with Overview.razor for the root route.

- Verification Step 4. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost`, open the Frontend in a browser at `/`, and visually confirm: (a) top menu bar renders, (b) side navigation renders, (c) "Ticket Overview" heading is visible, (d) placeholder content appears below the heading, (e) no layout issues or overlapping elements.

## Depends On
PH12-T02 (Create Side Navigation Menu — establishes NavMenu.razor with MudBlazor navigation links; PH12-T01 also must be complete since MainLayout depends on both for the full page structure)

## References
- [MudBlazor Container](https://mudblazor.com/components/container) — Documentation for MudContainer with maxWidth and fluid layout options
- [MudBlazor Grid](https://mudblazor.com/components/grid) — Documentation for MudGrid responsive grid system using xs/sm/md/lg/xl breakpoints
- [Blazor Routing](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing) — Official docs for `@page` directive and route handling in Blazor components
- Consideration: The root route `/` is claimed by Overview.razor, not Home.razor. Having two components with `@page "/"` causes routing ambiguity in Blazor. Home.razor is retained as a non-routed component to avoid breaking any potential references, but it no longer serves as the landing page.
- Evaluation: MudBlazor's grid system (`MudGrid` + `MudItem`) is chosen over CSS flexbox for the content layout because it provides built-in responsive breakpoints that align with MudBlazor's design tokens, ensuring consistent behavior across screen sizes without custom media queries.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, MudContainer, MudGrid, Razor Components, ASP.NET Core
