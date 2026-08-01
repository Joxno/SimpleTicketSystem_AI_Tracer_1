# Add Dynamic Step Input Sections

## Ticket ID
PH13-T03

## Ticket Title
Add Dynamic Step Input Sections for ImplementationSteps and ValidationSteps in NewTicket.razor

## Description & Scope

Replace the static placeholder step input fields in `NewTicket.razor` with dynamic, add/remove-capable step sections for both ImplementationSteps and ValidationSteps. The user should be able to click an "Add Step" button to append a new step entry, and each step entry should have a remove button (icon button) to delete it from the list. This replaces the single static `MudTextArea` placeholders established in PH13-T01 with a repeating set of indexed `MudTextField` or `MudTextArea` components, one per step.

The local model (`NewTicketModel`) will be updated to use `List<StepInput>` (mirroring the backend's `StepInputDto` shape with `Content` and `RequiredSkills` fields) instead of plain `List<string>`, so that the frontend model matches the API DTO structure more closely and supports per-step validation.

**In Scope:**
- Update `NewTicketModel.ImplementationSteps` from `List<string>` to `List<StepInput>` where `StepInput` has `Content` (string) and optionally `RequiredSkills` (List<string>?)
- Update `NewTicketModel.ValidationSteps` similarly
- Replace static placeholder text areas with a `@foreach` loop rendering one `MudTextArea` per step entry, each with an adjacent remove button (`MudIconButton`)
- Add "Add Step" buttons (`MudButton`) below each section that append a new empty step to the respective list
- Update the `ValidateSteps()` method from PH13-T02 to validate against the new model structure (checking each step's `Content` is not null/whitespace)
- Ensure per-step inline error display works with the dynamic layout

**Out of Scope:**
- Dependency selection dropdown (PH13-T04)
- Form submission / API call handling (PH13-T05)
- Toast notifications for errors (PH14-T01)
- RequiredSkills input field — the step model includes it structurally, but no UI is added for this optional field in this ticket

## Implementation Steps

### Phase 1: Update NewTicketModel to Use StepInput Type

- Step 1. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add a new class `StepInput` that mirrors the backend's `StepInputDto`. This replaces the plain `List<string>` step lists with typed entries supporting per-step content and optional skills.

```csharp
    public class StepInput
    {
        public string Content { get; set; } = string.Empty;
        public List<string>? RequiredSkills { get; set; }
    }
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 2. Update the `NewTicketModel` class in `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` to change `ImplementationSteps` and `ValidationSteps` from `List<string>` to `List<StepInput>`. Initialize `ImplementationSteps` with one empty entry (to maintain the existing single-step placeholder behavior), and leave `ValidationSteps` empty.

```csharp
    public class NewTicketModel
    {
        [Required(ErrorMessage = "Name is required.")]
        [MaxLength(200, ErrorMessage = "Name must not exceed 200 characters.")]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
        public List<StepInput> ImplementationSteps { get; set; } = new() { new StepInput() };
        public List<StepInput> ValidationSteps { get; set; } = new();
        public List<int> DependsOnIds { get; set; } = new();
    }
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Replace Static Step Inputs with Dynamic Repeating Sections

- Step 3. In the markup section of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, replace the static Implementation Steps placeholder (the single `MudTextArea` bound to `_model.ImplementationSteps[0]`) with a dynamic repeating section. Use a `@foreach` loop over `_model.ImplementationSteps` to render one step entry per item, each wrapped in a `MudCard` or `MudPaper` for visual grouping. Each step should have an indexed label (e.g., "Step 1", "Step 2"), a `MudTextArea` bound to the step's `Content`, and a remove button (`MudIconButton`) that calls a `RemoveImplementationStep(index)` method.

```razor
            <MudItem xs="12">
                <MudDivider />
                <MudText Typo="Typo.h6" Class="mt-4 mb-2">Implementation Steps</MudText>
                @for (int i = 0; i < _model.ImplementationSteps.Count; i++)
                {
                    <MudPaper Elevation="1" Class="mb-3 p-3">
                        <MudGrid>
                            <MudItem xs="11">
                                <MudTextArea @bind-Value="_model.ImplementationSteps[i].Content"
                                            Label="@($"Step {i + 1}")"
                                            Rows="3" />
                            </MudItem>
                            <MudItem xs="1" Class="d-flex align-center">
                                <MudIconButton Icon="Icons.Filled.Delete" Color="Color.Error"
                                              Size="Size.Small"
                                              OnClick="() => RemoveImplementationStep(i)"
                                              Tooltip="Remove step" />
                            </MudItem>
                        </MudGrid>
                    </MudPaper>
                }
            </MudItem>
```

The `@for` loop (not `@foreach`) is used so that the index is available for both binding and removal. Each step is wrapped in a `MudPaper` card with elevation for clear visual separation. The remove button uses `Icons.Filled.Delete` from MudBlazor's icon library.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 4. Similarly, replace the static Validation Steps placeholder with an identical dynamic repeating section for `_model.ValidationSteps`. Use the same card-based layout with indexed labels and remove buttons.

```razor
            <MudItem xs="12">
                <MudDivider />
                <MudText Typo="Typo.h6" Class="mt-4 mb-2">Validation Steps</MudText>
                @for (int i = 0; i < _model.ValidationSteps.Count; i++)
                {
                    <MudPaper Elevation="1" Class="mb-3 p-3">
                        <MudGrid>
                            <MudItem xs="11">
                                <MudTextArea @bind-Value="_model.ValidationSteps[i].Content"
                                            Label="@($"Step {i + 1}")"
                                            Rows="3" />
                            </MudItem>
                            <MudItem xs="1" Class="d-flex align-center">
                                <MudIconButton Icon="Icons.Filled.Delete" Color="Color.Error"
                                              Size="Size.Small"
                                              OnClick="() => RemoveValidationStep(i)"
                                              Tooltip="Remove step" />
                            </MudItem>
                        </MudGrid>
                    </MudPaper>
                }
            </MudItem>
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Add Step Management Methods (Add / Remove)

- Step 5. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add methods for adding and removing implementation steps. The add method appends a new empty `StepInput` to the list. The remove method removes the step at the given index, but ensures at least one step remains (to prevent an empty list that would cause binding errors).

```csharp
    private void AddImplementationStep()
    {
        _model.ImplementationSteps.Add(new StepInput());
    }

    private void RemoveImplementationStep(int Index)
    {
        if (_model.ImplementationSteps.Count > 1)
        {
            _model.ImplementationSteps.RemoveAt(Index);
        }
    }
```

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

- Step 6. Add the corresponding add/remove methods for validation steps in the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`.

```csharp
    private void AddValidationStep()
    {
        _model.ValidationSteps.Add(new StepInput());
    }

    private void RemoveValidationStep(int Index)
    {
        if (_model.ValidationSteps.Count > 1)
        {
            _model.ValidationSteps.RemoveAt(Index);
        }
    }
```

Note: The minimum count for validation steps is set to 1 as well, even though the list starts empty. This ensures that once a step is added, it cannot be completely removed — preventing binding issues if the user adds then removes all steps. If the list is initially empty (0 items), no cards are rendered and the "Add Step" button remains available.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Add "Add Step" Buttons Below Each Section

- Step 7. In the markup of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add a `MudButton` below each step section that calls the respective add method. Place it inside the same `<MudItem>` as the step cards, after the `@for` loop.

```razor
                <MudButton OnClick="AddImplementationStep" Variant="Variant.Outlined" Color="Color.Primary" Class="mt-2">
                    <ChildContent>
                        <MudIcon Icon="Icons.Filled.Add" /> Add Step
                    </ChildContent>
                </MudButton>
```

And similarly for validation steps:

```razor
                <MudButton OnClick="AddValidationStep" Variant="Variant.Outlined" Color="Color.Primary" Class="mt-2">
                    <ChildContent>
                        <MudIcon Icon="Icons.Filled.Add" /> Add Step
                    </ChildContent>
                </MudButton>
```

The button uses `Variant.Outlined` for a non-intrusive appearance, with an add icon prefix. The `Class="mt-2"` adds margin-top spacing from the step cards above.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 5: Update ValidateSteps Method for New Model Structure

- Step 8. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, update the existing `ValidateSteps()` method to work with the new `List<StepInput>` model structure instead of `List<string>`. The validation logic remains the same: check that no step's `Content` is null or whitespace.

```csharp
    private bool ValidateSteps()
    {
        var allSteps = _model.ImplementationSteps.Concat(_model.ValidationSteps).ToList();
        foreach (var step in allSteps)
        {
            if (string.IsNullOrWhiteSpace(step.Content))
            {
                return false;
            }
        }
        return true;
    }
```

This replaces the previous version that checked `step` directly (a string) with `step.Content` (the property on StepInput). The method is called by `HandleValidSubmit()` added in PH13-T02.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 6: Update Per-Step Error Display for Dynamic Layout

- Step 9. In the markup of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, update the step error display to show per-step validation errors within each card rather than a single section-level alert. Since Blazor's data annotation system cannot validate list elements directly, add a conditional check inside each step card that highlights the field if `_stepValidationFailed` is true and that specific step's content is empty/whitespace.

```razor
                    <MudPaper Elevation="1" Class="mb-3 p-3">
                        <MudGrid>
                            <MudItem xs="11">
                                <MudTextArea @bind-Value="_model.ImplementationSteps[i].Content"
                                            Label="@($"Step {i + 1}")"
                                            Rows="3"
                                            Error="@(_stepValidationFailed && string.IsNullOrWhiteSpace(_model.ImplementationSteps[i].Content))" />
                            </MudItem>
                            <MudItem xs="1" Class="d-flex align-center">
                                <MudIconButton Icon="Icons.Filled.Delete" Color="Color.Error"
                                              Size="Size.Small"
                                              OnClick="() => RemoveImplementationStep(i)"
                                              Tooltip="Remove step" />
                            </MudItem>
                        </MudGrid>
                    </MudPaper>
```

Setting the `Error` property on `MudTextArea` will display a red border and error indicator on the specific steps that are empty, providing targeted per-step feedback. Apply the same pattern to the Validation Steps section.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 7: Verify Build Compiles Cleanly

- Step 10. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `NewTicket.razor` compiles correctly with: (a) the new `StepInput` class, (b) updated model properties using `List<StepInput>`, (c) `@for` loops with indexed binding to step content, (d) `MudIconButton` components for remove actions, (e) add/remove methods, (f) the updated `ValidateSteps()` method accessing `step.Content`.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 8: Verify Dynamic Step Behavior at Runtime

- Step 11. Start the AppHost and navigate to `/new-ticket` to verify dynamic step management works correctly. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to the Frontend URL followed by `/new-ticket`. Perform these tests:

1. **Initial state:** One implementation step card is visible (from PH13-T01 initialization). No validation step cards are visible (empty list).
2. **Add Implementation Step:** Click "Add Step" under Implementation Steps — a new step card appears with label "Step 2". The original remains as "Step 1".
3. **Remove Implementation Step:** Click the delete icon on "Step 2" — it disappears, leaving only "Step 1". Attempting to remove the last remaining step should be blocked (minimum 1 step enforced).
4. **Add Validation Step:** Click "Add Step" under Validation Steps — a new validation step card appears labeled "Step 1".
5. **Multiple steps:** Add multiple steps of each type and verify they render correctly with sequential numbering.
6. **Validation feedback:** Enter content in some steps but leave others empty, then attempt submission (click the form submit button if present). Verify that empty steps show a red error border via the `Error` property on MudTextArea.

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` and confirm it contains: (a) `StepInput` class with `Content` property, (b) model using `List<StepInput>` for both step types, (c) `@for` loops rendering dynamic step cards, (d) add/remove methods, (e) "Add Step" buttons with MudIcon
- Verification Step 3. Start AppHost, navigate to `/new-ticket`, click "Add Step" and verify a new step card appears with correct numbering
- Verification Step 4. Click the delete icon on a step and verify it is removed from the list; verify that at least one step cannot be removed (minimum count enforcement)
- Verification Step 5. Leave some steps empty and attempt form submission — verify that empty steps show red error borders via MudTextArea's `Error` property

## Depends On
PH13-T02 (Implement Ticket Creation Form Validation — establishes the validation framework, `ValidateSteps()` method, `_stepValidationFailed` flag, and `HandleValidSubmit` guard that this ticket updates to work with the new step model)

## References
- [Blazor EditForm and Dynamic Lists](https://learn.microsoft.com/en-us/aspnet/core/blazor/forms-validation) — Blazor form binding with dynamic collections; important for understanding how `@for` loops with indexed bindings interact with EditForm's change tracking
- [MudBlazor Button Documentation](https://mudblazor.com/components/button) — MudButton with icon prefix, variant styles, and OnClick event handling
- [MudBlazor IconButton Documentation](https://mudblazor.com/components/icon-button) — MudIconButton for compact action buttons (used for step removal)
- [MudBlazor Paper/Card Documentation](https://mudblazor.com/components/paper) — MudPaper for visual grouping of step entries with elevation and padding
- [MudBlazor Icons](https://mudblazor.com/features/icons) — Icon library reference; `Icons.Filled.Add` and `Icons.Filled.Delete` used in this ticket
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) — New Ticket page design expectations from the system specification
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T03 is the third ticket in the CRUD pages feature set, enabling multi-step ticket creation
- Consideration: The `@for` loop (not `@foreach`) is used for step rendering because Blazor's diffing algorithm needs stable indices to track list changes. Using `@foreach` with anonymous iterators can cause binding issues when items are added or removed from the middle of a collection, as Blazor cannot reliably map old keys to new positions.
- Consideration: The minimum-step enforcement (at least 1 step per section) prevents edge cases where removing all steps would leave an empty list, causing index-out-of-range errors in the `@for` loop or binding failures. This is a defensive measure — the user can still submit with zero validation steps since that field is optional.
- Evaluation: `MudPaper` was chosen over `MudCard` for step grouping because MudPaper provides elevation and padding without the additional header/actions structure of MudCard, which would add unnecessary complexity for simple step entries.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components
