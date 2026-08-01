# Implement Ticket Creation Form Validation

## Ticket ID
PH13-T02

## Ticket Title
Implement Client-Side Form Validation for NewTicket.razor

## Description & Scope

Add client-side validation to the `NewTicket.razor` form created in PH13-T01, ensuring that invalid data cannot be submitted and errors are displayed inline next to each field. The validation rules mirror those enforced by the backend API (`CreateTicketRequestDto` and `_ValidateInput` in `TicketService`): Name is required with a maximum of 200 characters, and Step Content must not be null or empty for both ImplementationSteps and ValidationSteps.

This ticket adds data annotation attributes to the local `NewTicketModel` class, integrates `DataAnnotationsValidator` into the `EditForm`, and adds `ValidationMessage` components next to each input field so that errors appear inline as the user types or attempts submission.

**In Scope:**
- Add `[Required]` and `[MaxLength(200)]` data annotations to the `Name` property of `NewTicketModel` in `NewTicket.razor`
- Add `[Required]` validation for step content fields (ImplementationSteps and ValidationSteps) — since steps are stored as `List<string>`, implement a custom validation check or use `EditContext` validation to ensure no step entry is null/whitespace
- Add `<DataAnnotationsValidator>` inside the `<EditForm>` in `NewTicket.razor`
- Add `<ValidationMessage>` components for each input field so errors display inline
- Prevent form submission when validation fails by using `MudForm`'s built-in validation or an `OnValidSubmit` handler guard

**Out of Scope:**
- Dynamic step addition/removal (PH13-T03) — validation applies only to the static placeholder fields established in PH13-T01
- Dependency selection dropdown (PH13-T04)
- Form submission / API call handling (PH13-T05)
- Toast notifications for errors (PH14-T01)

## Implementation Steps

### Phase 1: Add Data Annotation Attributes to NewTicketModel

- Step 1. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add `using System.ComponentModel.DataAnnotations;` at the top of the file (before the `@page` directive) so that data annotation attributes are available for the model class.

```csharp
using System.ComponentModel.DataAnnotations;
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. In the `NewTicketModel` class inside `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add `[Required]` and `[MaxLength(200)]` attributes to the `Name` property to match the backend's `CreateTicketRequestDto.Name` validation rules.

```csharp
    public class NewTicketModel
    {
        [Required(ErrorMessage = "Name is required.")]
        [MaxLength(200, ErrorMessage = "Name must not exceed 200 characters.")]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
        public List<string> ImplementationSteps { get; set; } = new() { string.Empty };
        public List<string> ValidationSteps { get; set; } = new();
        public List<int> DependsOnIds { get; set; } = new();
    }
```

The `ErrorMessage` on each attribute provides a user-friendly message displayed by Blazor's validation system. The `[Required]` attribute rejects null or whitespace-only strings, matching the backend's `_ValidateInput` check (`string.IsNullOrWhiteSpace`). The `[MaxLength(200)]` matches the backend DTO constraint.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Add Data Annotations for Step Content Validation

- Step 3. Since `ImplementationSteps` and `ValidationSteps` are `List<string>` (not individual model properties with data annotations), standard `[Required]` on the list only checks that the list itself is not null — it does not validate each element's content. To enforce per-step validation, add a custom validation method in the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` that will be called during form submission to check that no step entry is null or whitespace-only.

```csharp
    private bool ValidateSteps()
    {
        var allSteps = _model.ImplementationSteps.Concat(_model.ValidationSteps).ToList();
        foreach (var step in allSteps)
        {
            if (string.IsNullOrWhiteSpace(step))
            {
                return false;
            }
        }
        return true;
    }
```

This method mirrors the backend's `_ValidateInput` logic that checks `Step.Content` is not null or whitespace. It will be called in the submit handler guard added in Phase 3.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Integrate DataAnnotationsValidator and ValidationMessage Components

- Step 4. In the markup section of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add a `<DataAnnotationsValidator>` component inside the `<EditForm>`. This component enables Blazor's built-in data annotation validation system to process the model attributes added in Phase 1. Place it as the first child of `<EditForm>`, before `<MudForm>`.

```razor
<EditForm Model="@_model" OnValidSubmit="HandleValidSubmit">
    <DataAnnotationsValidator />
    <MudForm Model="@_model">
        <!-- existing form content -->
    </MudForm>
</EditForm>
```

The `OnValidSubmit` handler will be the submission entry point (PH13-T05 will implement the actual API call). For this ticket, it serves as a guard that only fires when data annotation validation passes. The custom step validation from Step 3 will be called inside this handler to block submission if any step is empty.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 5. Add `<ValidationMessage>` components immediately after each input field in `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` so that validation errors appear inline next to the relevant field. Use the `For` expression to bind each message to the corresponding model property.

```razor
            <MudItem xs="12">
                <MudTextField @bind-Value="_model.Name" 
                              For="@(() => _model.Name)" 
                              Label="Name" 
                              HelperText="Required, max 200 characters" />
                <ValidationMessage For="@(() => _model.Name)" />
            </MudItem>
            <MudItem xs="12">
                <MudTextArea @bind-Value="_model.Description" 
                             For="@(() => _model.Description)" 
                             Label="Description" 
                             Rows="4" />
                <ValidationMessage For="@(() => _model.Description)" />
            </MudItem>
```

The `ValidationMessage` component will display the `ErrorMessage` from the data annotation attributes when validation fails. For Description (which has no annotations), it will show nothing, which is correct since Description is optional.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 6. Add `<ValidationMessage>` components for the step input fields in `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`. Since steps are stored as list elements (not direct model properties), use a generic validation message approach or add placeholder messages that will be enhanced when dynamic steps are added in PH13-T03. For now, add a simple alert-style error display controlled by the custom `ValidateSteps` method.

```razor
            <MudItem xs="12">
                <MudDivider />
                <MudText Typo="Typo.h6" Class="mt-4 mb-2">Implementation Steps</MudText>
                <MudTextArea @bind-Value="_model.ImplementationSteps[0]" 
                             Label="Step Content" 
                             Rows="3" />
                @if (_stepValidationFailed)
                {
                    <MudText Color="Color.Error" Class="mt-1">Step content cannot be empty.</MudText>
                }
            </MudItem>
```

Add a private boolean field `_stepValidationFailed` in the `@code` block that is set to `true` when `ValidateSteps()` returns false during submission attempt. This provides inline error feedback for step validation until PH13-T03 replaces this with per-step dynamic validation.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Implement Submit Guard that Validates Steps

- Step 7. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, implement the `HandleValidSubmit` method referenced in the EditForm's `OnValidSubmit`. This method should call `ValidateSteps()` and set `_stepValidationFailed = true` if validation fails, preventing any further action. The actual API submission will be added in PH13-T05.

```csharp
    private bool _stepValidationFailed = false;

    private void HandleValidSubmit()
    {
        if (!ValidateSteps())
        {
            _stepValidationFailed = true;
            StateHasChanged();
            return;
        }
        // PH13-T05: API call will be added here
    }
```

The `StateHasChanged()` call is necessary because Blazor does not automatically re-render after an `OnValidSubmit` handler returns. This ensures the error message for empty steps appears immediately.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 5: Verify Build Compiles Cleanly

- Step 8. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `NewTicket.razor` compiles correctly with: (a) the `using System.ComponentModel.DataAnnotations;` directive, (b) data annotation attributes on model properties, (c) `DataAnnotationsValidator` component resolving correctly, (d) `ValidationMessage` components with valid `For` expressions, (e) the custom `ValidateSteps()` method and `HandleValidSubmit` handler.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 6: Verify Validation Behavior at Runtime

- Step 9. Start the AppHost and navigate to `/new-ticket` to verify validation works correctly. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to the Frontend URL followed by `/new-ticket`. Perform these validation tests:

1. **Name required:** Leave Name empty, click submit (or trigger validation) — expect error message "Name is required." displayed inline below the Name field via `ValidationMessage`
2. **Name max length:** Enter more than 200 characters in Name — expect error message "Name must not exceed 200 characters." displayed inline
3. **Step content non-empty:** Leave the Implementation Steps text area empty, attempt submission — expect "_stepValidationFailed" error text "Step content cannot be empty." to appear below the step field
4. **Valid input:** Enter a valid Name (e.g., "Test Ticket") and fill in step content — no validation errors should appear; `HandleValidSubmit` proceeds past the guard (but does nothing yet since API call is PH13-T05)

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` and confirm it contains: (a) `using System.ComponentModel.DataAnnotations;`, (b) `[Required]` and `[MaxLength(200)]` on the Name property, (c) `<DataAnnotationsValidator />` inside EditForm, (d) `<ValidationMessage>` components for each input field
- Verification Step 3. Start AppHost, navigate to `/new-ticket`, leave Name empty and attempt submission — verify inline error "Name is required." appears below the Name field
- Verification Step 4. Enter >200 characters in Name and attempt submission — verify inline error about max length appears
- Verification Step 5. Leave step content fields empty and submit — verify that `_stepValidationFailed` error message displays for empty steps

## Depends On
PH13-T01 (Create NewTicket.razor Page Structure — establishes the form structure, model class, and input fields that this ticket adds validation to)

## References
- [Blazor EditForm Validation](https://learn.microsoft.com/en-us/aspnet/core/blazor/forms-validation) — Official documentation for Blazor form validation with `EditForm`, `DataAnnotationsValidator`, and `ValidationMessage`
- [MudBlazor Form Documentation](https://mudblazor.com/components/form) — MudForm component reference for integration with Blazor's EditForm validation system
- [System.ComponentModel.DataAnnotations](https://learn.microsoft.com/en-us/dotnet/api/system.componentmodel.dataannotations) — Reference for `[Required]`, `[MaxLength]` and other data annotation attributes used in this ticket
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) — New Ticket page design expectations from the system specification
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T02 is the second ticket in the CRUD pages feature set, building on PH13-T01
- Consideration: The step validation uses a custom method (`ValidateSteps`) rather than data annotations because steps are stored as `List<string>` elements, not individual model properties. Data annotations apply to properties, not collection elements. This approach will be replaced with per-step validation when dynamic step management is added in PH13-T03.
- Evaluation: `[MaxLength(200)]` was chosen over a custom length validator because it directly matches the backend DTO constraint on `CreateTicketRequestDto.Name`, ensuring frontend and backend validation rules are consistent without introducing a separate custom attribute.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components, Data Annotations Validation
