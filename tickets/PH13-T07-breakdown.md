# Implement Edit Form with Pre-Filled Data in EditTicket.razor

## Ticket ID
PH13-T07

## Ticket Title
Implement Edit Form with Pre-Filled Data from Loaded Ticket Details

## Description & Scope

Replace the placeholder UI in `EditTicket.razor` (created by PH13-T06) with a full edit form that pre-populates all fields from the loaded `TicketDetailDto`. The form mirrors the structure of `NewTicket.razor` but is adapted for editing: it loads existing data into an edit model, renders dynamic step sections populated from the ticket's ImplementationSteps and ValidationSteps collections, shows a multi-select dropdown for dependency selection pre-checked with existing dependency IDs, and applies the same client-side validation rules as the create form (Name required + max 200 chars, Step Content non-null/non-empty).

This ticket transforms `EditTicket.razor` from a data-loading skeleton into a functional edit form ready for submission handling in PH13-T08. The form does not yet call the API on submit — that is covered by PH13-T08.

**In Scope:**
- Define an `EditTicketModel` class in `EditTicket.razor` matching the shape of `UpdateTicketRequestDto` (all fields optional/partial)
- Add a method to map loaded `TicketDetailDto` data into `EditTicketModel` for form binding
- Call this mapping method after `_ticket` is populated in `LoadTicketAsync()` or `OnParametersSetAsync`
- Replace placeholder UI with an `<EditForm>` + `<MudForm>` structure bound to the edit model
- Add MudBlazor input fields: Name (`MudTextField`), Description (`MudTextArea`), Status display, dynamic step sections for ImplementationSteps and ValidationSteps pre-filled from loaded data, and a multi-select dropdown for dependencies with existing selections pre-checked
- Apply same validation rules as NewTicket.razor (PH13-T02): `[Required]`, `[MaxLength(200)]` on Name; custom step content validation

**Out of Scope:**
- Update submission handler calling PUT /api/tickets/{id} (PH13-T08)
- Delete confirmation dialog (PH13-T09)
- Toast notifications for errors (PH14-T01/PH14-T02)
- Status change functionality (handled via separate status workflow, not part of edit form)

## Implementation Steps

### Phase 1: Define EditTicketModel Class in EditTicket.razor

- Step 1. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add a using directive for data annotations at the top of the file (before the `@page` directive) so that validation attributes are available:

```csharp
using System.ComponentModel.DataAnnotations;
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, define an `EditTicketModel` class that mirrors the shape of `UpdateTicketRequestDto`. All fields are optional (nullable or have default values) to support partial updates, matching the backend's PUT semantics documented in SDS section 6.1:

```csharp
    public class EditTicketModel
    {
        [Required(ErrorMessage = "Name is required.")]
        [MaxLength(200, ErrorMessage = "Name must not exceed 200 characters.")]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public List<string> ImplementationSteps { get; set; } = new();
        public List<string> ValidationSteps { get; set; } = new();
        public List<int> DependsOnIds { get; set; } = new();
    }
```

The model uses `List<string>` for steps (content only, not full StepDetailDto objects) because the edit form only needs to send step content back to the API. The backend will handle replacing existing steps with the updated collection. Validation attributes match those used in NewTicketModel from PH13-T02.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Add Edit Model Field and Data Mapping Method

- Step 3. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add a private field for the edit model instance that will be bound to the form:

```csharp
    private EditTicketModel _editModel = new();
```

This field holds the current state of the form and is updated from `_ticket` after data loading completes.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 4. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add a method `PopulateEditModel()` that maps the loaded `TicketDetailDto` into the `EditTicketModel`. This extracts step content from `StepDetailDto` objects and copies scalar fields:

```csharp
    private void PopulateEditModel()
    {
        if (_ticket == null)
            return;

        _editModel = new EditTicketModel
        {
            Name = _ticket.Name,
            Description = _ticket.Description,
            ImplementationSteps = _ticket.ImplementationSteps
                .Select(s => s.Content)
                .ToList(),
            ValidationSteps = _ticket.ValidationSteps
                .Select(s => s.Content)
                .ToList(),
            DependsOnIds = _ticket.DependsOnIds.ToList()
        };
    }
```

The method uses LINQ `Select` to extract the `Content` property from each `StepDetailDto`, converting the API's step detail objects into simple strings suitable for form binding. The `_ticket` field is populated by PH13-T06's `LoadTicketAsync()` method, so this mapping runs after data loading completes.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Integrate Data Mapping into Loading Lifecycle

- Step 5. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, modify the existing `LoadTicketAsync()` method (created in PH13-T06) to call `PopulateEditModel()` after successfully loading ticket data. Add the mapping call inside the try block, after `_ticket` is assigned:

```csharp
    private async Task LoadTicketAsync()
    {
        try
        {
            _ticket = await TicketApi.GetDetailAsync(Id);
            PopulateEditModel();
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

Calling `PopulateEditModel()` inside the try block ensures it only runs when data loads successfully. On failure, `_editModel` retains its default empty state and the error UI is shown instead of the form.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Add EditForm with MudBlazor Input Fields for Name and Description

- Step 6. In the markup section of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, replace the existing placeholder UI (the info alert "Edit form will be implemented in the next phase") inside the `_ticket != null` conditional block with an `<EditForm>` + `<MudForm>` structure bound to `_editModel`. Add a `DataAnnotationsValidator` for validation support, and input fields for Name and Description:

```razor
else if (_ticket != null)
{
    <h2>Edit Ticket: @(_ticket.Name)</h2>

    <EditForm Model="@_editModel">
        <DataAnnotationsValidator />
        <MudForm Model="@_editModel">
            <MudGrid>
                <MudItem xs="12">
                    <MudTextField @bind-Value="_editModel.Name"
                                  For="@(() => _editModel.Name)"
                                  Label="Name"
                                  HelperText="Required, max 200 characters" />
                    <ValidationMessage For="@(() => _editModel.Name)" />
                </MudItem>
                <MudItem xs="12">
                    <MudTextArea @bind-Value="_editModel.Description"
                                 For="@(() => _editModel.Description)"
                                 Label="Description"
                                 Rows="4" />
                </MudItem>
            </MudGrid>
        </MudForm>
    </EditForm>
}
```

The form is wrapped inside the existing `_ticket != null` conditional block so it only renders after data loads. The `h2` heading shows the ticket name for context. Name and Description fields are pre-filled from `_editModel` which was populated by `PopulateEditModel()`. ValidationMessage provides inline error display matching PH13-T02's approach in NewTicket.razor.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 5: Add Dynamic Step Sections Pre-Filled from Loaded Data

- Step 7. Inside the `<MudGrid>` of the EditForm in `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add dynamic step sections for ImplementationSteps and ValidationSteps. Use `@foreach` loops to render one `MudTextArea` per existing step, pre-filled with the step's content from `_editModel`. Each step is rendered as a separate input field within its own `<MudItem>`:

```razor
                <MudItem xs="12">
                    <MudDivider />
                    <MudText Typo="Typo.h6" Class="mt-4 mb-2">Implementation Steps</MudText>
                    @for (int i = 0; i < _editModel.ImplementationSteps.Count; i++)
                    {
                        <MudTextArea @bind-Value="_editModel.ImplementationSteps[i]"
                                     Label="Step @(i + 1)"
                                     Rows="3" />
                        @if (_stepValidationFailed && i < _editModel.ImplementationSteps.Count)
                        {
                            if (string.IsNullOrWhiteSpace(_editModel.ImplementationSteps[i]))
                            {
                                <MudText Color="Color.Error" Class="mt-1">Step content cannot be empty.</MudText>
                            }
                        }
                    }
                </MudItem>
                <MudItem xs="12">
                    <MudDivider />
                    <MudText Typo="Typo.h6" Class="mt-4 mb-2">Validation Steps</MudText>
                    @for (int i = 0; i < _editModel.ValidationSteps.Count; i++)
                    {
                        <MudTextArea @bind-Value="_editModel.ValidationSteps[i]"
                                     Label="Step @(i + 1)"
                                     Rows="3" />
                        @if (_stepValidationFailed && i < _editModel.ValidationSteps.Count)
                        {
                            if (string.IsNullOrWhiteSpace(_editModel.ValidationSteps[i]))
                            {
                                <MudText Color="Color.Error" Class="mt-1">Step content cannot be empty.</MudText>
                            }
                        }
                    }
                </MudItem>
```

The `@for` loop iterates over the step lists, rendering one text area per step. Each field is bound to `_editModel.ImplementationSteps[i]` or `_editModel.ValidationSteps[i]`, so edits update the model in real-time via two-way binding. The step validation error display mirrors PH13-T02's approach: it shows an error message only when `_stepValidationFailed` is true AND the specific step content is empty/whitespace.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 6: Add Step Validation Method and Submit Guard

- Step 8. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add a boolean field `_stepValidationFailed` and a `ValidateSteps()` method identical to PH13-T02's approach, plus an `OnValidSubmit` handler that guards against empty step content:

```csharp
    private bool _stepValidationFailed = false;

    private bool ValidateSteps()
    {
        var allSteps = _editModel.ImplementationSteps.Concat(_editModel.ValidationSteps).ToList();
        foreach (var step in allSteps)
        {
            if (string.IsNullOrWhiteSpace(step))
            {
                return false;
            }
        }
        return true;
    }

    private void HandleValidSubmit()
    {
        if (!ValidateSteps())
        {
            _stepValidationFailed = true;
            StateHasChanged();
            return;
        }
        // PH13-T08: API call will be added here
    }
```

Add `OnValidSubmit="HandleValidSubmit"` to the `<EditForm>` element. This validation guard prevents form submission when any step is empty, matching the backend's `_ValidateInput` logic in TicketService. The actual PUT API call will be implemented in PH13-T08.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 7: Add Dependency Selection Multi-Select Dropdown with Pre-Selected Values

- Step 9. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add a field to hold the list of available tickets for the dependency dropdown, and a method to load them from the API:

```csharp
    private List<SummaryTicketDto> _availableTickets = new();

    private async Task LoadAvailableTicketsAsync()
    {
        try
        {
            _availableTickets = await TicketApi.GetAllAsync();
        }
        catch
        {
            // If loading available tickets fails, the dropdown will be empty but form still works
        }
    }
```

Call `LoadAvailableTicketsAsync()` from within `OnParametersSetAsync` alongside `LoadTicketAsync()`, or call it after `_ticket` loads. The available tickets list is needed to populate the multi-select dropdown options. Exclude the current ticket (with ID == Id) from the list to prevent self-dependency:

```csharp
    protected override async Task OnParametersSetAsync()
    {
        await LoadTicketAsync();
        _availableTickets = (await TicketApi.GetAllAsync())
            .Where(t => t.Id != Id)
            .ToList();
    }
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

- Step 10. Inside the `<MudGrid>` of the EditForm in `SimpleTicketSystem.Frontend/Pages/EditTicket.razor`, add a dependency selection section using `MudSelect` with multi-select mode enabled. Bind to `_editModel.DependsOnIds` so that existing dependencies are pre-selected:

```razor
                <MudItem xs="12">
                    <MudDivider />
                    <MudText Typo="Typo.h6" Class="mt-4 mb-2">Dependencies</MudText>
                    <MudSelect @bind-SelectedValues="_editModel.DependsOnIds"
                               MultiSelection="true"
                               Dense="true"
                               Label="Select tickets this depends on"
                               HelperText="This ticket cannot start until selected tickets are completed">
                        @foreach (var t in _availableTickets)
                        {
                            <MudMultipleSelectedItem Value="@t.Id">
                                @(t.Name) (ID: @(t.Id))
                            </MudMultipleSelectedItem>
                        }
                    </MudSelect>
                </MudItem>
```

The `@bind-SelectedValues` directive binds the multi-select to `_editModel.DependsOnIds`, which was pre-populated from `_ticket.DependsOnIds` by `PopulateEditModel()`. This means existing dependencies are automatically selected when the form renders. The user can add or remove selections, and changes update the model via two-way binding.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 8: Verify Build Compiles Cleanly

- Step 11. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `EditTicket.razor` compiles correctly with: (a) the `using System.ComponentModel.DataAnnotations;` directive, (b) the `EditTicketModel` class with validation attributes, (c) the `PopulateEditModel()` method using LINQ on StepDetailDto collections, (d) the modified `LoadTicketAsync()` calling `PopulateEditModel()`, (e) EditForm + MudForm structure with model binding to `_editModel`, (f) dynamic step rendering via `@for` loops, (g) `MudSelect` multi-select component for dependencies, (h) `DataAnnotationsValidator` and `ValidationMessage` components.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 9: Verify Form Renders with Pre-Filled Data at Runtime

- Step 12. Start the AppHost and navigate to an existing ticket's edit page to verify pre-filled data renders correctly. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to `/tickets/1/edit` (or any valid ticket ID) and perform these verification steps:

1. **Page loads without errors** — no routing or component exceptions
2. **Name field is pre-filled** with the existing ticket name from `_ticket.Name`
3. **Description field is pre-filled** with the existing description text (if present)
4. **Implementation Steps section** renders one MudTextArea per existing implementation step, each showing the correct step content
5. **Validation Steps section** renders one MudTextArea per existing validation step, each showing the correct step content
6. **Dependencies dropdown** shows available tickets and pre-selects the existing dependency IDs from `_ticket.DependsOnIds`
7. **Editing a field** (e.g., change Name) updates the model in real-time via two-way binding — verify by checking that the input reflects typed changes immediately
8. **Validation works** — leave Name empty and attempt submission, expect inline error "Name is required." below the Name field
9. **Step validation works** — clear one step's content and attempt submission, expect "Step content cannot be empty." error below that specific step

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/tickets/1/edit` (or any valid ticket ID), and verify the edit form renders with all fields pre-populated from existing ticket data: Name, Description, ImplementationSteps, ValidationSteps, and DependsOnIds
- Verification Step 3. Verify that each step input field shows the correct content from the loaded ticket by comparing form values against known ticket data (created via API or previous tickets)
- Verification Step 4. Verify the dependency multi-select dropdown pre-selects existing dependencies and lists other available tickets as options (excluding the current ticket to prevent self-dependency)
- Verification Step 5. Leave Name empty and attempt submission — verify inline error "Name is required." appears below the Name field via `ValidationMessage`
- Verification Step 6. Clear one step's content in either ImplementationSteps or ValidationSteps section, then attempt submission — verify "Step content cannot be empty." error appears below that specific step field
- Verification Step 7. Inspect `SimpleTicketSystem.Frontend/Pages/EditTicket.razor` and confirm it contains: (a) `EditTicketModel` class with `[Required]` and `[MaxLength(200)]` on Name, (b) `PopulateEditModel()` method mapping TicketDetailDto to EditTicketModel via LINQ Select on step Content fields, (c) `LoadTicketAsync()` calling `PopulateEditModel()`, (d) EditForm bound to `_editModel` with DataAnnotationsValidator, (e) dynamic step rendering via `@for` loops, (f) MudSelect multi-select for dependencies bound to `_editModel.DependsOnIds`

## Depends On
PH13-T06 (Create EditTicket.razor Page Structure — provides the page skeleton with route definition, URL parameter binding, service injection, data loading logic via `LoadTicketAsync()`, and the `_ticket` field holding loaded TicketDetailDto data)

## References
- [MudBlazor Select Documentation](https://mudblazor.com/components/select) — MudSelect multi-select mode for dependency dropdown with pre-selected values
- [MudBlazor Form Documentation](https://mudblazor.com/components/form) — EditForm + DataAnnotationsValidator integration pattern
- [MudBlazor TextArea Documentation](https://mudblazor.com/components/text-area) — MudTextArea for step content input fields
- [Blazor Two-Way Binding](https://learn.microsoft.com/aspnet/core/blazor/data-binding) — `@bind-Value` and collection indexing patterns for dynamic form fields
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) — Edit ticket page design expectations from the system specification
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T07 is part of the CRUD pages feature set
- Consideration: The edit form uses `EditTicketModel` (a local class) rather than binding directly to `TicketDetailDto`. This separation prevents mutation of the loaded API data and allows independent validation state. On submit, `_editModel` will be mapped to `UpdateTicketRequestDto` in PH13-T08 before calling the API.
- Consideration: The dependency dropdown excludes the current ticket ID from available options to prevent self-referential dependencies. This is a client-side guard; the backend also validates this via circular dependency detection (PH6-T05).
- Evaluation: `MudSelect` with `MultiSelection="true"` was chosen over a custom checkbox list for dependency selection because it provides built-in multi-select semantics, keyboard navigation, and consistent styling. The `@bind-SelectedValues` directive handles pre-selection automatically when bound to `_editModel.DependsOnIds`.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, Entity Framework Core
