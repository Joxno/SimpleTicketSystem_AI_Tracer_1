# Implement Update Submission Handler in EditTicket.razor

## Ticket ID
PH13-T08

## Ticket Title
Implement Form Update Submission Handler that Calls PUT /api/tickets/{id} and Navigates on Success

## Description & Scope

Replace the placeholder comment in `EditTicket.razor`'s `HandleValidSubmit()` method (created by PH13-T07) with a complete update submission handler. The handler will map the local `EditTicketModel` to an `UpdateTicketRequestDto`, call the backend PUT /api/tickets/{id} endpoint via `TicketApiClient.UpdateAsync()`, and navigate the user back to the Overview page on success. On failure, display an error message using MudBlazor's snackbar service (`ISnackbar`).

This ticket completes the EditTicket editing flow by connecting the edit form UI (built in PH13-T06 through PH13-T07) to the backend API's update endpoint. The handler is triggered by `EditForm`'s `OnValidSubmit`, which fires only after data annotation validation passes and custom step content validation succeeds (both implemented in PH13-T07).

**In Scope:**
- Add `@inject ISnackbar Snackbar` directive to EditTicket.razor for error toast display
- Implement a static mapping method to convert `EditTicketModel` to `UpdateTicketRequestDto`
- Replace the placeholder comment in `HandleValidSubmit()` with async API call logic calling `TicketApi.UpdateAsync(Id, requestDto)`
- Add `_isSubmitting` guard flag to prevent double-submission during async operation
- On success: navigate to `/` (Overview page) using `NavigationManager.NavigateTo("/")`
- On failure: display error message via snackbar with exception detail
- Update the submit button text and disabled state based on `_isSubmitting`

**Out of Scope:**
- Delete confirmation dialog (PH13-T09)
- Toast notification helper methods (PH14-T01/PH14-T02 — this ticket uses `ISnackbar` directly)
- Global error boundary component (PH14-T03)
- Loading spinners for async operations (PH14-T05)

## Implementation Steps

### Phase 1: Add Snackbar Service Injection to EditTicket.razor

- Step 1. At the top of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add an `@inject` directive for MudBlazor's snackbar service after the existing `@inject` directives (for `ITicketApiClient` and `NavigationManager`). This enables error toast display on API failures:

```razor
@inject ISnackbar Snackbar
```

The `ISnackbar` service is registered by MudBlazor's DI setup in `Program.cs`. The `<MudSnackbar />` component was added to `App.razor` in PH13-T05, so toast rendering infrastructure is already in place.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 2: Add Submitting State Guard Field

- Step 2. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add a private boolean field `_isSubmitting` to prevent double-submission during async operations. Place this alongside the existing state fields (`_stepValidationFailed`, `_isLoading`, etc.):

```csharp
    private bool _isSubmitting = false;
```

This flag mirrors the approach used in PH13-T05's NewTicket creation handler. It prevents duplicate API calls when the user rapidly clicks submit or presses Enter multiple times during form submission. The server-side validation will also catch issues, but client-side guards improve UX by failing fast before making an API call.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Implement EditTicketModel to UpdateTicketRequestDto Mapping Method

- Step 3. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add a private static method `MapToUpdateDto()` that converts the local `EditTicketModel` into an `UpdateTicketRequestDto` compatible with PUT /api/tickets/{id}. This mapping sends only non-empty fields (partial update semantics), matching the backend's design documented in SDS section 6.1:

```csharp
    static UpdateTicketRequestDto MapToUpdateDto(EditTicketModel Model)
    {
        return new UpdateTicketRequestDto(
            Name: string.IsNullOrWhiteSpace(Model.Name) ? null : Model.Name,
            Description: string.IsNullOrWhiteSpace(Model.Description) ? null : Model.Description,
            Status: null, // Not changed via edit form — status workflow is separate
            ImplementationSteps: Model.ImplementationSteps.Count > 0
                ? Model.ImplementationSteps.Select(s => new StepInputDto { Content = s }).ToList()
                : null,
            ValidationSteps: Model.ValidationSteps.Count > 0
                ? Model.ValidationSteps.Select(s => new StepInputDto { Content = s }).ToList()
                : null,
            DependsOnIds: Model.DependsOnIds.Count > 0 ? Model.DependsOnIds : null);
    }
```

The mapping sends `null` for optional fields when they are empty (no steps, no dependencies), allowing the server to preserve existing values — this implements partial update semantics. The `Status` field is always `null` because status changes follow a separate workflow not handled by the edit form. Step lists are converted from simple strings (`EditTicketModel.ImplementationSteps`) to `StepInputDto` objects expected by the API. Note that `StepInputDto.RequiredSkills` is left as default (null) since the edit form does not collect required skills data — only step content is editable.

- Relevant Skills: csharp-code-style, refactoring-mappers

### Phase 4: Implement HandleValidSubmit with API Call and Navigation Logic

- Step 4. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, replace the existing placeholder `HandleValidSubmit()` method (from PH13-T07) with a complete async implementation. The method performs these actions in sequence: (a) check double-submission guard, (b) call the API to update the ticket via PUT /api/tickets/{id}, (c) navigate or show error based on result:

```csharp
    private async Task HandleValidSubmit()
    {
        if (_isSubmitting) return; // Prevent double-submission
        _isSubmitting = true;

        try
        {
            var requestDto = MapToUpdateDto(_editModel);
            await TicketApi.UpdateAsync(Id, requestDto);

            // Success: navigate to Overview page
            Nav.NavigateTo("/");
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to update ticket: {ex.Message}", Severity.Error);
        }
        finally
        {
            _isSubmitting = false;
        }
    }
```

The `_isSubmitting` guard prevents double-submission by returning early if the method is already running. The `ValidateSteps()` check from PH13-T07 runs before this method is called (via EditForm's validation pipeline), so step content validation is already enforced here. On success, `NavigationManager.NavigateTo("/")` redirects to the Overview page where updated ticket data should appear in the table. On failure, a snackbar error toast displays the exception message for user feedback.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 5: Add Submit Button with Conditional Text and Disabled State

- Step 5. Inside the `<MudForm>` element in `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, after the closing `</MudGrid>` tag, add a submit button section with appropriate spacing. Use `MudButton` with `ButtonType="Submit"` to trigger form submission, and disable it during async operation using `_isSubmitting`:

```razor
        <MudItem xs="12" Class="mt-4">
            <MudDivider />
            <MudButton ButtonType="Submit"
                       Color="Color.Primary"
                       Variant="Variant.Filled"
                       Disabled="@_isSubmitting"
                       Class="mt-3">
                @_isSubmitting ? "Updating..." : "Update Ticket"
            </MudButton>
        </MudItem>
```

The button text changes to "Updating..." while the async operation is in progress, providing visual feedback. `ButtonType="Submit"` tells Blazor to trigger the EditForm's submission pipeline (validation → OnValidSubmit). The `Disabled` attribute prevents clicking during an active request. This mirrors the submit button pattern from PH13-T05's NewTicket page.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 6: Verify Build Compiles Cleanly

- Step 6. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `EditTicket.razor` compiles correctly with: (a) the `@inject ISnackbar Snackbar` directive, (b) the `_isSubmitting` field, (c) the `MapToUpdateDto()` static method using `UpdateTicketRequestDto` and `StepInputDto` types from the API's Dtos namespace, (d) the async `HandleValidSubmit` method calling `TicketApi.UpdateAsync(Id, requestDto)` with proper exception handling, (e) the submit button with conditional text ("Updating..." / "Update Ticket") and disabled state bound to `_isSubmitting`.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 7: Verify End-to-End Update Flow at Runtime

- Step 7. Start the AppHost and test the complete ticket update flow through the Blazor UI. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to `/tickets/1/edit` (or any valid ticket ID) and perform the following verification steps:

1. **Edit a field** — change the Name or Description, then click "Update Ticket"
2. **Verify success navigation** — on success, the page navigates to `/` (Overview) and the updated ticket data appears in the table with changed values reflected
3. **Verify error handling** — intentionally cause an API failure (e.g., by stopping the backend temporarily or submitting invalid dependency IDs that trigger circular dependency detection), then verify a snackbar error toast appears with the exception message
4. **Double-click protection** — rapidly double-click the submit button during a valid submission and verify only one update is sent to the server (no duplicate API calls)
5. **Partial update verification** — edit only the Name field, leave other fields unchanged, then submit — verify that Description, Steps, and Dependencies are preserved from before (not cleared), confirming partial update semantics work correctly

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/tickets/1/edit`, change the Name field, click "Update Ticket", and verify navigation to Overview with updated ticket data visible in the table
- Verification Step 3. Verify partial update semantics: edit only one field (e.g., Description), submit, then re-open the edit page — confirm that unchanged fields (Name, Steps, Dependencies) retain their original values
- Verification Step 4. Rapidly double-click the submit button during a valid submission and verify only one PUT request is sent to `/api/tickets/{id}` (check browser DevTools Network tab for single request)
- Verification Step 5. Inspect `SimpleTicketSystem.Frontend/Pages/EditTicket.razor` and confirm: (a) `@inject ISnackbar Snackbar` directive present, (b) `_isSubmitting` boolean field exists, (c) `MapToUpdateDto()` method maps EditTicketModel to UpdateTicketRequestDto with null-for-empty semantics, (d) `HandleValidSubmit` is async, calls `TicketApi.UpdateAsync(Id, requestDto)`, navigates on success, shows snackbar error on failure
- Verification Step 6. Inspect the submit button in markup and confirm: (a) `ButtonType="Submit"`, (b) `Disabled="@_isSubmitting"`, (c) conditional text showing "Updating..." during submission and "Update Ticket" otherwise

## Depends On
PH13-T07 (Implement Edit Form with Pre-Filled Data — provides the edit form structure, EditTicketModel class, HandleValidSubmit placeholder, ValidateSteps() method, _editModel field, and all MudBlazor input fields needed for data collection before submission)

## References
- [Blazor EditForm Documentation](https://learn.microsoft.com/aspnet/core/blazor/forms-validation) — EditForm lifecycle, OnValidSubmit, DataAnnotationsValidator integration; form submission pipeline
- [MudBlazor Snackbar Documentation](https://mudblazor.com/components/snackbar) — ISnackbar service usage for toast notifications; requires `<MudSnackbar />` in component tree (added in PH13-T05)
- [NavigationManager.NavigateTo](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.components.routing.navigationmanager.navigateto) — Programmatic navigation in Blazor; use "/" to navigate to root Overview page
- [SDS Section 6.1 - API Endpoints](system_design_specification.md#6-api-endpoints) — PUT /api/tickets/{id} endpoint contract with partial update semantics; accepts UpdateTicketRequestDto and returns TicketDetailDto
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T08 completes the edit flow by connecting form to API
- Consideration: The `HandleValidSubmit` method uses a `_isSubmitting` guard flag rather than relying solely on button disabling. This is because the button's `Disabled` attribute can be bypassed (e.g., keyboard Enter key submission). The server-side validation in TicketService will also catch invalid data, but client-side guards improve UX by failing fast before making an API call.
- Consideration: The mapping method sends `null` for empty optional fields to implement partial update semantics. This means if the user clears all steps and submits, the existing steps are preserved (not deleted). If step deletion is needed in the future, a separate UI mechanism or API change will be required.
- Evaluation: Direct use of `ISnackbar.Add()` was chosen over creating a helper method here because PH14-T01/PH14-T02 will introduce structured toast helpers with consistent messaging patterns. This ticket uses snackbar directly to avoid premature abstraction — the helper methods from PH14 will be retroactively applied across all pages in that phase.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, HttpClient, System.Text.Json, NavigationManager
