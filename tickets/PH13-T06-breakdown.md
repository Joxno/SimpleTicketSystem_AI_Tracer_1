# Create EditTicket.razor Page Structure

## Ticket ID
PH13-T06

## Ticket Title
Create EditTicket.razor Page Structure with Route Definition and Initial Ticket Data Loading

## Description & Scope

Create the `EditTicket.razor` page in the Blazor frontend that allows editing an existing ticket by its ID. This page will be accessible at the route `/tickets/{id:int}/edit`, where `{id}` is a URL parameter representing the ticket to edit. On page load, the component will call the API's GET /api/tickets/{id} endpoint to fetch the full ticket details (including steps and dependencies) via `TicketApiClient.GetDetailAsync()`, storing the result for use by subsequent form population in PH13-T07.

This ticket establishes the page skeleton: route registration, URL parameter binding, service injection, data loading logic, and a basic placeholder UI that confirms the page renders correctly with loaded data. The actual edit form fields (pre-populated from loaded data) will be built in PH13-T07.

**In Scope:**
- Create `EditTicket.razor` file under `SimpleTicketSystem.Frontend/Pages/`
- Define route `/tickets/{id:int}/edit` using `@page` directive
- Bind the `{id}` URL parameter to a component property via `@bind` or `[SupplyParameterFromRoute]`
- Inject `ITicketApiClient` and `NavigationManager` services
- Implement an async initialization method that calls GET /api/tickets/{id} to load ticket details
- Store loaded data in a private field (`TicketDetailDto`) for use by the edit form (PH13-T07)
- Display a loading state while data is being fetched, and an error message if loading fails
- Add basic placeholder UI showing that the page renders with the ticket name

**Out of Scope:**
- Edit form fields pre-populated from loaded data (PH13-T07)
- Update submission handler calling PUT /api/tickets/{id} (PH13-T08)
- Delete confirmation dialog (PH13-T09)
- Toast notifications for load failures (PH14-T01/PH14-T02)

## Implementation Steps

### Phase 1: Create EditTicket.razor Page File and Route Definition

- Step 1. Create a new file `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`. Add the page directive to define the route with an integer parameter for the ticket ID. Use `@page "/tickets/{id:int}/edit"` to restrict `{id}` to integer values only, preventing invalid routes like `/tickets/abc/edit`.

```razor
@page "/tickets/{id:int}/edit"
<h1>Edit Ticket</h1>
```

Blazor's routing system will automatically match the `{id:int}` constraint and pass the value to a bound parameter in the component. The `:int` constraint ensures non-numeric IDs result in a 404 rather than a parsing error.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Bind URL Parameter and Add Service Injections

- Step 2. In `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add the `@inject` directives for the services needed to load ticket data and handle navigation. Place these after the `@page` directive at the top of the file:

```razor
@inject ITicketApiClient TicketApi
@inject NavigationManager Nav
```

These inject the API client service (created in PH11-T03) for calling GET /api/tickets/{id}, and Blazor's built-in `NavigationManager` for redirecting on errors or 404 conditions. Both are already registered as scoped services in `Program.cs`.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

- Step 3. In the same file, add a `@code` block with a parameter property to receive the `{id}` value from the route. Use Blazor's `[SupplyParameterFromRoute]` attribute (available in .NET 8+) or `[CascadingParameter]` approach. Since the project targets .NET 10, use `[SupplyParameterFromRoute]` for clean URL parameter binding:

```csharp
@code {
    [SupplyParameterFromRoute]
    public int Id { get; set; }
}
```

This attribute tells Blazor to automatically extract the `id` value from the route template and assign it to the `Id` property. No manual parsing of query strings or navigation state is needed.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Add Data Fields and Loading State Variables

- Step 4. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add private fields to hold the loaded ticket data, loading state, and error information. These will be used by both the UI (for conditional rendering) and PH13-T07 (for form population):

```csharp
    // Loaded ticket data for editing
    private TicketDetailDto? _ticket = null;
    private bool _isLoading = true;
    private string? _loadError = null;
```

The `_ticket` field stores the full detail DTO returned by GET /api/tickets/{id}, including steps and dependencies. The `_isLoading` flag controls display of a loading spinner or placeholder UI. The `_loadError` field captures any exception message for display if the API call fails (e.g., ticket not found, network error).

- Relevant Skills: csharp-code-style

### Phase 4: Implement Ticket Data Loading Method

- Step 5. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add an async method `LoadTicketAsync()` that calls the API endpoint GET /api/tickets/{id} using the injected `ITicketApiClient`. Use `GetDetailAsync(Id)` to fetch full ticket details including steps and dependencies:

```csharp
    private async Task LoadTicketAsync()
    {
        try
        {
            _ticket = await TicketApi.GetDetailAsync(Id);
        }
        catch (Exception ex)
        {
            _loadError = $"Failed to load ticket: {ex.Message}";
        }
        finally
        {
            _isLoading = false;
        }
    }
```

The method sets `_isLoading = false` in the `finally` block so that both success and failure cases stop the loading indicator. On 404 (ticket not found), the API client will throw an exception which is caught and stored in `_loadError`. The `TicketDetailDto` type matches the API's response shape from GET /api/tickets/{id}.

- Relevant Skills: csharp-code-style, best-practices-blazor-wasm-api-backend, setup-blazor-wasm-project

### Phase 5: Override OnParametersSetAsync to Load Data on Initialization

- Step 6. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, override `OnParametersSetAsync` to call `LoadTicketAsync()` when the page initializes. This lifecycle method runs after route parameters are set, ensuring `Id` is available before making the API call:

```csharp
    protected override async Task OnParametersSetAsync()
    {
        await LoadTicketAsync();
    }
```

Using `OnParametersSetAsync` (rather than `OnInitializedAsync`) ensures that route parameters like `{id}` are already bound to the component before data loading begins. This is critical because `Id` must be populated before calling `GetDetailAsync(Id)`. Additionally, if the user navigates back to this page with a different `{id}`, `OnParametersSetAsync` will fire again and reload the correct ticket data.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 6: Add Placeholder UI with Loading/Error States

- Step 7. In the markup section of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add conditional rendering blocks for loading, error, and success states. This provides visual feedback during data loading and handles edge cases like invalid ticket IDs or network failures:

```razor
@if (_isLoading)
{
    <MudProgress Linear="true" Indeterminate="true" Class="mt-4" />
}
else if (_loadError != null)
{
    <MudAlert Severity="Severity.Error" Variant="Variant.Filled">
        @_loadError
    </MudAlert>
}
else if (_ticket != null)
{
    <MudText Typo="Typo.h6" Class="mt-4">
        Editing: @(_ticket.Name) (ID: @(_ticket.Id))
    </MudText>
    <MudAlert Severity="Severity.Info" Variant="Variant.Outlined" Class="mt-2">
        Edit form will be implemented in the next phase.
    </MudAlert>
}
else
{
    <MudAlert Severity="Severity.Warning" Variant="Variant.Filled">
        Ticket data could not be loaded.
    </MudAlert>
}
```

The loading state shows a linear indeterminate progress bar while the API call is in flight. On error, a red alert displays the exception message. On success, the ticket name and ID are shown as confirmation that data loaded correctly, with an info alert noting that the edit form is not yet implemented (PH13-T07). The final `else` branch handles the unlikely case where `_ticket` is null but no error occurred.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 7: Verify Build Compiles Cleanly

- Step 8. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `EditTicket.razor` compiles correctly with: (a) the `@page` directive with route constraint `{id:int}`, (b) `[SupplyParameterFromRoute]` attribute on the `Id` property, (c) service injections for `ITicketApiClient` and `NavigationManager`, (d) the `LoadTicketAsync()` method using `TicketDetailDto`, (e) conditional rendering blocks in markup.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 8: Verify Page Renders at Runtime with Correct Data Loading

- Step 9. Start the AppHost and navigate to the EditTicket page for an existing ticket ID. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to `/tickets/1/edit` (or any valid ticket ID) and perform the following verification steps:

1. Verify that the page loads without routing errors or component exceptions
2. Confirm a loading progress bar appears briefly while data is fetched
3. After loading, verify the ticket name and ID are displayed correctly in the "Editing:" text
4. Navigate to `/tickets/99999/edit` (an invalid/non-existent ID) — verify an error alert appears with a meaningful message about the ticket not being found
5. Check browser DevTools Network tab to confirm a GET request was made to `/api/tickets/{id}` with the correct ID value

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/tickets/1/edit` (or any valid ticket ID), and verify the page loads showing "Editing: [ticket name] (ID: [id])" after a brief loading state
- Verification Step 3. Navigate to `/tickets/99999/edit` (non-existent ID) and confirm an error alert is displayed with a meaningful failure message
- Verification Step 4. Inspect `SimpleTicketSystem.Frontend/Pages/EditTicket.razor` and confirm: (a) `@page "/tickets/{id:int}/edit"` directive, (b) `[SupplyParameterFromRoute]` on `Id` property, (c) `@inject ITicketApiClient TicketApi`, (d) `LoadTicketAsync()` method calling `TicketApi.GetDetailAsync(Id)`, (e) `OnParametersSetAsync` override that calls `LoadTicketAsync()`, (f) conditional rendering for loading/error/success states
- Verification Step 5. Check browser DevTools Network tab while navigating to `/tickets/1/edit` and confirm a GET request is made to `/api/tickets/1` returning the full ticket detail DTO

## Depends On
PH13-T05 (Implement Create Submission Handler — completes NewTicket page infrastructure including API client registration, snackbar setup in App.razor, and shared service registrations needed by EditTicket)

## References
- [Blazor Route Parameters](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing#route-parameters-and-constraints) — Route parameter binding with constraints like `{id:int}`; `[SupplyParameterFromRoute]` attribute for automatic parameter injection in .NET 8+
- [Blazor Component Lifecycle](https://learn.microsoft.com/aspnet/core/blazor/lifecycle) — `OnParametersSetAsync` runs after parameters are set, making it the correct lifecycle hook for route-dependent data loading
- [MudBlazor Progress Component](https://mudblazor.com/components/progress) — Linear indeterminate progress bar for loading states
- [SDS Section 6.1 - API Endpoints](system_design_specification.md#6-api-endpoints) — GET /api/tickets/{id} endpoint contract returning `TicketDetailDto` with full steps and dependencies
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T06 establishes the page structure; PH13-T07 will add form fields; PH13-T08 will implement update submission
- Consideration: The EditTicket page reuses the same API client (`ITicketApiClient`) and DTO types as NewTicket. This means `TicketDetailDto` is used both for loading data (GET) and as the source for populating edit form fields in PH13-T07. The edit form will map from `TicketDetailDto` to a local model, then back to an `UpdateTicketRequestDto` on submission.
- Evaluation: `[SupplyParameterFromRoute]` was chosen over manual parameter extraction because it is the standard .NET 8+ approach for route parameters, reducing boilercode and potential bugs in URL parsing. Since the project targets .NET 10, this attribute is fully supported.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, HttpClient, System.Text.Json, NavigationManager
