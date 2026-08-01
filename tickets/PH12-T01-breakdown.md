# Create Top Menu Bar Component for Blazor Frontend

## Ticket ID
PH12-T01

## Ticket Title
Create Top Menu Bar Component to Display Application Name and Current Page Context

## Description & Scope

Create a dedicated top navigation bar component (`TopMenuBar.razor`) that displays the application name ("SimpleTicketSystem") and provides page context awareness across all pages in the Blazor WebAssembly frontend. This replaces the default template's minimal "top-row" div with a proper MudBlAppBar-based navigation element consistent with the MudBlazor design system already configured in PH11-T02.

This component will be rendered inside `MainLayout.razor` so it appears on every page automatically, providing visual branding and orientation for the user.

**In Scope:**
- Create a new Blazor component `TopMenuBar.razor` using MudBlazor's `MudAppBar` component
- Display the application name ("SimpleTicketSystem") as the primary title in the app bar
- Add a brief subtitle or tagline describing the application purpose (e.g., "Development Task Tracker")
- Integrate the TopMenuBar into `MainLayout.razor`, replacing the existing default "top-row" div with the About link
- Style the app bar to match MudBlazor's design system conventions

**Out of Scope:**
- Page-specific context display (e.g., showing current page title dynamically — that will be handled in PH12-T03 when Overview.razor is built)
- User authentication / login state (no auth per SDS design decision #1)
- Side navigation menu content (PH12-T02)

## Implementation Steps

### Phase 1: Create TopMenuBar Component

- Step 1. Create the directory `SimpleTicketSystem.Frontend/Components/` to host reusable UI components. This follows Blazor convention for shared component organization, keeping them separate from page-specific Razor files in `Pages/`.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. Create file `SimpleTicketSystem.Frontend/Components/TopMenuBar.razor` with the following content. Use MudBlazor's `MudAppBar` as the root element for a proper top navigation bar with built-in elevation and responsive behavior:

```razor
<MudAppBar Color="Color.Primary" Elevation="1">
    <MudText Typo="Typo.h6" GutterBottom="false">SimpleTicketSystem</MudText>
    <MudSpacer />
    <MudText Typo="Typo.subtitle1" GutterBottom="false" Style="opacity: 0.8;">Development Task Tracker</MudText>
    <MudIconButton Icon="@Icons.Filled.Home" Href="/" Edge="Edge.End" />
</MudAppBar>
```

The `MudAppBar` provides a sticky top bar with Material Design styling. The application name is displayed prominently on the left using `Typo.h6`. A subtitle ("Development Task Tracker") sits to the right of the title, separated by `MudSpacer` which pushes it toward the right edge. A home icon button (`Icons.Filled.Home`) provides quick navigation back to the overview page from any location in the app. The `Color.Primary` setting uses the MudBlazor theme's primary color for visual consistency.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Integrate TopMenuBar into MainLayout

- Step 3. Update `SimpleTicketSystem.Frontend/Layout/MainLayout.razor` to include the TopMenuBar component and remove the default template's "top-row" div with the About link. Replace the entire file content with this updated layout that uses MudBlazor components for a cohesive design:

```razor
@inherits LayoutComponentBase
<MudAppBar Color="Color.Primary" Elevation="1">
    <MudText Typo="Typo.h6" GutterBottom="false">SimpleTicketSystem</MudText>
    <MudSpacer />
    <MudText Typo="Typo.subtitle1" GutterBottom="false" Style="opacity: 0.8;">Development Task Tracker</MudText>
    <MudIconButton Icon="@Icons.Filled.Home" Href="/" Edge="Edge.End" />
</MudAppBar>

<div class="page">
    <div class="sidebar">
        <NavMenu />
    </div>

    <main>
        <article class="content px-4">
            @Body
        </article>
    </main>
</div>
```

The TopMenuBar (rendered inline as MudAppBar) is placed above the page structure, replacing both the old "top-row" div and keeping the sidebar + main content area. The `MudAppBar` naturally sits at the top of the viewport. The existing sidebar with NavMenu and the main content area are preserved for use by PH12-T02 (side navigation) and subsequent page components.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Verify Build and Visual Rendering

- Step 4. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `TopMenuBar.razor` compiles correctly with MudBlazor components and that `MainLayout.razor` renders the app bar properly.

- Relevant Skills: setup-dotnet-project, csharp-code-style

- Step 5. Start the AppHost and visually verify the top menu bar renders correctly. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then open a browser to the Frontend URL (check Aspire Dashboard for the assigned port) and verify:
1. The app bar appears at the top of every page with "SimpleTicketSystem" as the title
2. The subtitle "Development Task Tracker" is visible to the right
3. The home icon button navigates back to `/` when clicked
4. The sidebar (NavMenu placeholder) and main content area still render below the app bar

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Components/TopMenuBar.razor` — verify it exists, uses `<MudAppBar>` as root element, displays "SimpleTicketSystem" title, includes a subtitle, and has a home icon button with `Href="/"`.

- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Layout/MainLayout.razor` — confirm the old "top-row" div with the About link is removed, and the MudAppBar (TopMenuBar) is rendered above the page structure containing sidebar and main content.

- Verification Step 4. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost`, open the Frontend in a browser, and visually confirm the top menu bar renders correctly on all pages with proper branding, subtitle, and home button functionality.

## Depends On
PH11-T06 (Configure Router for Deep Linking — ensures routing infrastructure is in place so the home icon button's `Href="/"` resolves correctly)

## References
- [MudBlazor AppBar](https://mudblazor.com/components/app-bar) — Official documentation for MudAppBar component, including color, elevation, and layout properties
- [MudBlazor Text](https://mudblazor.com/components/text) — Documentation for MudText with Typo variants (h6, subtitle1, etc.)
- [MudBlazor Spacer](https://mudblazor.com/components/spacer) — Flexbox spacer component for layout within AppBar and other containers
- Consideration: The TopMenuBar is rendered inline in MainLayout.razor rather than as a separate imported component to avoid unnecessary abstraction at this stage. As the app grows, it may be extracted into a dedicated `TopMenuBar.razor` component file for reusability — but keeping it inline reduces complexity for Phase 12.
- Evaluation: MudBlazor's MudAppBar is chosen over custom CSS-based top bars because it provides built-in Material Design styling, responsive behavior, and consistent theming with the rest of the UI components already in use.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, MudAppBar, Razor Components, ASP.NET Core
