# Configure Router for Deep Linking in Blazor WebAssembly Frontend

## Ticket ID
PH11-T06

## Ticket Title
Configure Blazor Router for Deep Linking with EditTicket Route and Initial URL State Parsing

## Description & Scope

Configure the Blazor `Router` component in `App.razor` to support deep linking — enabling users to navigate directly to any page (including the EditTicket page at `/tickets/{id:int}/edit`) via a bookmarked or shared URL, with application state restored from URL query parameters on initial load. This also ensures the EditTicket route is explicitly defined so that direct navigation to an edit URL works without a 404.

This builds on PH11-T05 (AppStateService) which provides the mechanism for reading/writing URL query parameters. This ticket wires the Router to use AppStateService during startup and defines the EditTicket route in App.razor.

**In Scope:**
- Update `App.razor` to add a `Navigating` event handler that integrates with AppStateService for initial URL state parsing on first load
- Define the EditTicket route (`/tickets/{id:int}/edit`) explicitly in App.razor or via a page component so deep links to edit pages resolve correctly
- Ensure the Router component is configured to support history-based navigation (default Blazor behavior, but verified and documented)
- Create the `EditTicket.razor` page skeleton with the `@page` directive for the edit route
- Integrate AppStateService initialization into the application startup flow in Program.cs

**Out of Scope:**
- Building the actual EditTicket form UI (Phase 13 — PH13-T06)
- Creating Overview or NewTicket pages (Phase 12/13)
- Implementing navigation menu components (Phase 12 — PH12-T01/T02)

## Implementation Steps

### Phase 1: Create EditTicket Page Skeleton

- Step 1. Create `SimpleTicketSystem.Frontend/Pages/EditTicket.razor` to define the edit ticket page route. Add the `@page` directive for `/tickets/{id:int}/edit` so the Blazor Router can discover this route for deep linking. Include a placeholder body and inject AppStateService for future use:

```razor
@page "/tickets/{id:int}/edit"
@inject Services.IAppStateService AppStateService

<h1>Edit Ticket</h1>
<p id="edit-ticket-placeholder">Edit ticket form will be implemented in Phase 13.</p>

@code {
    [SupplyParameterFromQuery]
    public int Id { get; set; }

    protected override Task OnInitializedAsync()
    {
        AppStateService.SetSelectedTicketId(Id);
        return base.OnInitializedAsync();
    }
}
```

The `[SupplyParameterFromQuery]` attribute on the `Id` property tells Blazor to bind the route parameter `{id:int}` automatically. The `OnInitializedAsync` override sets the selected ticket ID in AppStateService so that any component subscribing to state changes is aware of which ticket is being edited. This skeleton page ensures the route exists for deep linking; the actual form will be built in PH13-T06/PH13-T07.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Configure Router in App.razor for Deep Linking

- Step 2. Update `SimpleTicketSystem.Frontend/App.razor` to configure the Router component with a `Navigating` handler that ensures AppStateService is initialized from URL query parameters on first load. Replace the current minimal Router configuration with one that handles initial navigation state:

```razor
@using Microsoft.AspNetCore.Components.Routing
@inject Services.IAppStateService? AppStateService

<Router AppAssembly="@typeof(App).Assembly" NotFoundPage="typeof(Pages.NotFound)">
    <Found Context="routeData">
        <RouteView RouteData="@routeData" DefaultLayout="@typeof(Layout.MainLayout)" />
        <FocusOnNavigate RouteData="@routeData" Selector="h1" />
    </Found>
</Router>

@code {
    private bool _stateInitialized = false;

    protected override async Task OnInitializedAsync()
    {
        if (!_stateInitialized && AppStateService is not null)
        {
            await AppStateService.InitializeFromUrlAsync();
            _stateInitialized = true;
        }
        await base.OnInitializedAsync();
    }
}
```

The code block in App.razor calls `InitializeFromUrlAsync()` once during the first render cycle, ensuring that URL query parameters are parsed before any child components mount. The `_stateInitialized` guard prevents re-initialization on subsequent renders (e.g., after navigation). This approach is preferred over calling it in Program.cs because the Blazor component lifecycle ensures NavigationManager is fully initialized at this point, avoiding potential issues with premature access to the URI.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, troubleshooting-blazor-wasm

### Phase 3: Update Program.cs for Router Deep Linking Support

- Step 3. Update `SimpleTicketSystem.Frontend/Program.cs` to remove the AppStateService initialization call that was added in PH11-T05 (since it is now handled inside App.razor's lifecycle). The current Program.cs calls `InitializeFromUrlAsync()` after Build() — this should be removed to avoid double-initialization and to follow Blazor best practices where component-level initialization happens within the component lifecycle:

Remove these lines from Program.cs if present:
```csharp
// REMOVE THIS BLOCK - moved to App.razor OnInitializedAsync
var t_AppState = t_Host.Services.GetRequiredService<IAppStateService>();
await t_AppState.InitializeFromUrlAsync();
```

The updated `Program.cs` should look like this (keeping existing service registrations intact):

```csharp
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SimpleTicketSystem.Frontend;

var t_Builder = WebAssemblyHostBuilder.CreateDefault(args);

// Required on .NET 10 for environment variable injection from Aspire gateway
t_Builder.Configuration.AddEnvironmentVariables();

t_Builder.RootComponents.Add<App>("#app");
t_Builder.RootComponents.Add<HeadOutlet>("head::after");

t_Builder.Services.AddHttpClient("Api", Client =>
{
    var t_ApiUrl = t_Builder.Configuration["ApiBaseUrl"] ?? "/";
    Client.BaseAddress = new Uri(t_ApiUrl);
});

// Register AppStateService as singleton (shared state across all components)
t_Builder.Services.AddSingleton<Services.IAppStateService, Services.AppStateService>();

await t_Builder.Build().RunAsync();
```

Moving initialization from Program.cs to App.razor ensures that `NavigationManager` is fully ready — in Blazor WASM, calling NavigationManager methods too early (before the component tree is rendered) can result in an empty URI or failed query string parsing. The component lifecycle guarantees proper ordering.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, troubleshooting-blazor-wasm

### Phase 4: Verify Deep Linking Works End-to-End

- Step 4. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `EditTicket.razor` compiles with the `[SupplyParameterFromQuery]` attribute and that App.razor's code block is syntactically valid.

- Relevant Skills: setup-dotnet-project

- Step 5. Start the AppHost and verify deep linking works for all routes. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Then perform these manual verification steps in a browser:
1. Navigate to `http://localhost:<port>/tickets/1/edit` — confirm the EditTicket page loads (showing the placeholder text), not a 404
2. Navigate to `http://localhost:<port>?status=Draft&search=test` — verify query parameters are parsed by AppStateService (the URL should be preserved)
3. Navigate directly to `http://localhost:<port>/tickets/5/edit?status=InProgress` — verify both the route parameter AND query params work together
4. Refresh any of the above URLs — confirm state survives page refresh

- Relevant Skills: setup-blazor-wasm-project, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects.

- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Pages/EditTicket.razor` — verify it has `@page "/tickets/{id:int}/edit"`, the `[SupplyParameterFromQuery]` attribute on the Id property, and calls `AppStateService.SetSelectedTicketId(Id)` in OnInitializedAsync.

- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/App.razor` — confirm it contains a code block with `OnInitializedAsync` that calls `AppStateService.InitializeFromUrlAsync()` guarded by `_stateInitialized`.

- Verification Step 4. Inspect `SimpleTicketSystem.Frontend/Program.cs` — confirm the AppStateService initialization call has been removed (moved to App.razor), and only DI registration remains.

- Verification Step 5. Start the AppHost with `dotnet run --project SimpleTicketSystem.AppHost`, navigate directly to `/tickets/1/edit` in a browser, and verify the page renders without a 404 error — confirming deep linking to the edit route works.

## Depends On
PH11-T05 (AppStateService for State Management — provides IAppStateService with InitializeFromUrlAsync used by App.razor)

## References
- [Blazor Router component](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing?view=aspnetcore-10.0#router-component) — Official docs for the Router component, including NotFoundPage, Found, RouteView, and SupplyParameterFromQuery
- [Blazor routing and navigation](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing?view=aspnetcore-10.0) — Comprehensive guide to route definitions, route parameters, and deep linking in Blazor
- [SupplyParameterFromQuery attribute](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing?view=aspnetcore-10.0#parameter-supplier-from-the-query-string) — Docs for binding query string values to component properties automatically
- Consideration: Initializing AppStateService in App.razor's OnInitializedAsync rather than Program.cs avoids timing issues with NavigationManager not being ready yet. In Blazor WASM, the host builder runs before the component tree exists, so NavigationManager may return an empty URI if accessed too early.
- Evaluation: The Router component in Blazor WASM uses the HTML5 History API by default (hash-based routing is opt-in via `PreferExactUrlMatching="false"`). Default behavior supports clean URLs and deep linking out of the box — no special configuration needed beyond defining routes with @page directives.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, Router Component, Deep Linking, NavigationManager, SupplyParameterFromQuery, URL Query Parameters
