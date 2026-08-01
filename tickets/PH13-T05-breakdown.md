# Implement Create Submission Handler for NewTicket.razor

## Ticket ID
PH13-T05

## Ticket Title
Implement Form Submission Handler in NewTicket.razor that Calls API and Navigates on Success

## Description & Scope

Implement the form submission handler (`HandleValidSubmit`) in `NewTicket.razor` that collects the validated form data, maps it to the API's `CreateTicketRequestDto`, calls the backend POST /api/tickets endpoint via `TicketApiClient.CreateAsync()`, and navigates the user back to the Overview page on success. On failure, display an error message using MudBlazor's snackbar service (registered in PH11-T02) or fall back to an inline `<MudAlert>` if snackbar is not yet available.

This ticket completes the NewTicket creation flow by connecting the form UI (built in PH13-T01 through PH13-T04) to the backend API. The handler will be triggered by `EditForm`'s `OnValidSubmit`, which fires only after data annotation validation passes (PH13-T02).

**In Scope:**
- Implement `HandleValidSubmit` async method in the `@code` block of `NewTicket.razor`
- Map the local `NewTicketModel` to a `CreateTicketRequestDto` compatible with the API's POST /api/tickets endpoint
- Inject and use `ITicketApiClient` (from PH11-T03) to call `CreateAsync()`
- On success: navigate to `/` (Overview page) using `NavigationManager.NavigateTo()`
- On failure: display error message via MudBlazor snackbar (`ISnackbar`) or inline `<MudAlert>` fallback
- Add a "Submit" / "Create Ticket" button (`MudButton`) at the bottom of the form that triggers submission
- Disable the submit button during async operation to prevent double-submission

**Out of Scope:**
- Toast notification helper methods (PH14-T02 — this ticket uses `ISnackbar` directly)
- EditTicket page implementation (PH13-T06 through PH13-T08)
- Global error boundary component (PH14-T03)
- Loading spinners for async operations (PH14-T05)

## Implementation Steps

### Phase 1: Add Service Injections to NewTicket.razor Code Block

- Step 1. At the top of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add `@inject` directives for the services needed by the submission handler. Add these after the existing `@page` directive and any `using` statements:

```razor
@inject ITicketApiClient TicketApi
@inject NavigationManager Nav
@inject ISnackbar Snackbar
```

These inject the API client service (created in PH11-T03), Blazor's navigation manager, and MudBlazor's snackbar for toast notifications. All three are registered as scoped services in `Program.cs` — `ITicketApiClient` from PH11-T03, `NavigationManager` is built-in to Blazor, and `ISnackbar` is registered by the MudBlazor service collection added in PH11-T02.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 2: Implement Model-to-DTO Mapping Method

- Step 2. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add a private static method to map the local `NewTicketModel` to the API's `CreateTicketRequestDto`. This mapping converts the frontend model structure (which uses `StepInput` objects) into the shape expected by the backend API (`StepInputDto`).

```csharp
    static CreateTicketRequestDto MapToApiDto(NewTicketModel Model)
    {
        return new CreateTicketRequestDto(
            Name: Model.Name,
            Description: Model.Description,
            Status: null, // Server applies default status from config
            ImplementationSteps: Model.ImplementationSteps.Count > 0
                ? Model.ImplementationSteps.Select(s => new StepInputDto(s.Content, s.RequiredSkills)).ToList()
                : null,
            ValidationSteps: Model.ValidationSteps.Count > 0
                ? Model.ValidationSteps.Select(s => new StepInputDto(s.Content, s.RequiredSkills)).ToList()
                : null,
            DependsOnIds: Model.DependsOnIds.Count > 0 ? Model.DependsOnIds : null);
    }
```

The mapping sends `null` for optional fields when they are empty (no steps, no dependencies), allowing the server to apply defaults. The `Status` field is always `null` so the server uses its configured default status from `TicketWorkflowConfig.DefaultStatus`. Step lists are converted from `StepInput` (frontend model) to `StepInputDto` (API DTO shape).

- Relevant Skills: csharp-code-style, refactoring-mappers

### Phase 3: Implement HandleValidSubmit Method with API Call and Navigation

- Step 3. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, implement the `HandleValidSubmit` async method that will be called by `EditForm.OnValidSubmit`. This method performs three actions in sequence: (a) validate step content, (b) call the API to create the ticket, (c) navigate or show error based on result.

```csharp
    private bool _isSubmitting = false;

    private async Task HandleValidSubmit()
    {
        if (_isSubmitting) return; // Prevent double-submission
        _isSubmitting = true;

        // Custom step validation — data annotations don't validate list elements
        if (!ValidateSteps())
        {
            Snackbar.Add("All step content fields must have text.", Severity.Error);
            _isSubmitting = false;
            return;
        }

        try
        {
            var requestDto = MapToApiDto(_model);
            await TicketApi.CreateAsync(requestDto);
            
            // Success: navigate to Overview page
            Nav.NavigateTo("/");
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to create ticket: {ex.Message}", Severity.Error);
        }
        finally
        {
            _isSubmitting = false;
        }
    }
```

The `_isSubmitting` flag prevents double-submission by returning early if the method is already running. The `ValidateSteps()` call (from PH13-T02) ensures step content is not empty/whitespace before sending to the API — this catches validation that data annotations cannot handle for list elements. On success, `NavigationManager.NavigateTo("/")` redirects to the Overview page where the new ticket should appear. On failure, a snackbar error toast displays the exception message.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 4: Update EditForm to Use HandleValidSubmit as OnValidSubmit Handler

- Step 4. In the markup section of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, update the `<EditForm>` element to set `OnValidSubmit="HandleValidSubmit"`. This connects Blazor's validation pipeline to our submission handler — the method only fires when data annotation validation passes.

```razor
<EditForm Model="@_model" OnValidSubmit="HandleValidSubmit">
    <DataAnnotationsValidator />
    <MudForm Model="@_model">
        <!-- existing form content -->
    </MudForm>
</EditForm>
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 5: Add Submit Button at Bottom of Form

- Step 5. After the closing `</MudGrid>` tag but still inside `<MudForm>`, add a submit button section with appropriate spacing. Use `MudButton` with `Type="submit"` to trigger form submission, and disable it during async operation using `_isSubmitting`. Add a visual separator before the button area.

```razor
        <MudItem xs="12" Class="mt-4">
            <MudDivider />
            <MudButton ButtonType="Submit" 
                       Color="Color.Primary" 
                       Variant="Variant.Filled"
                       Disabled="@_isSubmitting"
                       Class="mt-3">
                @_isSubmitting ? "Creating..." : "Create Ticket"
            </MudButton>
        </MudItem>
```

The button text changes to "Creating..." while the async operation is in progress, providing visual feedback. `ButtonType="Submit"` tells Blazor to trigger the EditForm's submission pipeline (validation → OnValidSubmit). The `Disabled` attribute prevents clicking during an active request.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 6: Add MudSnackbar Component to App Root for Toast Rendering

- Step 6. In `SimpleTicketSystem.Frontend/App.razor`, add the `<MudSnackbar />` component at the bottom of the component tree (after `<Router>`). This is required for snackbar toast messages to actually render on screen — without it, calls to `Snackbar.Add()` will have no visual effect.

```razor
<MudSnackbar />
```

Place this after the `<Router>` element so that snackbars appear above all page content with proper z-index layering. This component was not added in PH11-T02 (which only registered MudBlazor services) — it needs to be present in the component tree for toast rendering to work.

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 7: Verify Build Compiles Cleanly

- Step 7. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `NewTicket.razor` compiles correctly with: (a) the new `@inject` directives for `ITicketApiClient`, `NavigationManager`, and `ISnackbar`, (b) the `MapToApiDto` static method using `CreateTicketRequestDto` and `StepInputDto` types from the Services namespace, (c) the `HandleValidSubmit` async method with proper exception handling, (d) the submit button with conditional text and disabled state, (e) `<MudSnackbar />` in `App.razor`.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 8: Verify End-to-End Ticket Creation at Runtime

- Step 8. Start the AppHost and test the complete ticket creation flow through the Blazor UI. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to `/new-ticket` and perform the following verification steps:

1. Fill in a valid Name (e.g., "Test Ticket"), optional Description, add at least one Implementation Step with content, and click "Create Ticket"
2. Verify that on success, the page navigates to `/` (Overview) and the new ticket appears in the table
3. Navigate back to `/new-ticket`, fill in a Name but leave all step fields empty, then submit — verify an error snackbar appears saying "All step content fields must have text."
4. Leave the Name field empty and click submit — verify data annotation validation blocks submission with inline error message ("Name is required.")
5. Fill in valid data, then immediately double-click the submit button rapidly — verify only one ticket is created (no duplicate submissions)
6. Check the API directly via Swagger (`/swagger`) or `curl` to confirm the ticket was persisted correctly with all fields including steps and dependencies

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/new-ticket`, fill in valid form data, click "Create Ticket", and verify navigation to Overview with the new ticket visible in the table
- Verification Step 3. Submit an empty Name field and confirm inline validation error appears; submit with empty step content and confirm snackbar error toast displays
- Verification Step 4. Rapidly double-click the submit button during a valid submission and verify only one ticket is created (no duplicates)
- Verification Step 5. Inspect `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` and confirm: (a) `@inject` directives for `ITicketApiClient`, `NavigationManager`, `ISnackbar`, (b) `MapToApiDto` method exists, (c) `HandleValidSubmit` calls `TicketApi.CreateAsync()` then navigates or shows error, (d) submit button with conditional text and disabled state
- Verification Step 6. Inspect `SimpleTicketSystem.Frontend/App.razor` and confirm `<MudSnackbar />` is present in the component tree

## Depends On
PH13-T04 (Add Dependency Selection Dropdown — completes the form fields needed for submission), PH13-T03 (Add Dynamic Step Input Sections — provides step management methods and `StepInput` model type), PH13-T02 (Implement Ticket Creation Form Validation — provides `ValidateSteps()` method and data annotation validation infrastructure), PH11-T03 (Create TicketApiClient Service — provides the API client for calling POST /api/tickets)

## References
- [Blazor EditForm Documentation](https://learn.microsoft.com/aspnet/core/blazor/forms-validation) — EditForm lifecycle, OnValidSubmit, DataAnnotationsValidator, and ValidationMessage integration
- [MudBlazor Snackbar Documentation](https://mudblazor.com/components/snackbar) — ISnackbar service usage for toast notifications; requires `<MudSnackbar />` in component tree
- [MudBlazor Button Documentation](https://mudblazor.com/components/button) — MudButton with ButtonType="Submit" for form submission triggering
- [NavigationManager.NavigateTo](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.components.routing.navigationmanager.navigateto) — Programmatic navigation in Blazor; use "/" to navigate to root Overview page
- [SDS Section 6.1 - API Endpoints](system_design_specification.md#6-api-endpoints) — POST /api/tickets endpoint contract including request/response shapes and status codes
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T05 is the ticket that connects form UI to API for creation
- Consideration: The `HandleValidSubmit` method uses a `_isSubmitting` guard flag rather than relying solely on button disabling. This is because the button's `Disabled` attribute can be bypassed (e.g., keyboard Enter key submission). The server-side validation in TicketService will also catch invalid data, but client-side guards improve UX by failing fast before making an API call.
- Evaluation: Direct use of `ISnackbar.Add()` was chosen over creating a helper method here because PH14-T01/PH14-T02 will introduce structured toast helpers with consistent messaging patterns. This ticket uses snackbar directly to avoid premature abstraction — the helper methods from PH14 will be retroactively applied across all pages in that phase.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, HttpClient, System.Text.Json, NavigationManager
