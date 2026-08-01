# Create NewTicket.razor Page Structure

## Ticket ID
PH13-T01

## Ticket Title
Create NewTicket.razor Page Structure with MudBlazor Form for Ticket Creation

## Description & Scope

Create the foundational page structure for the "New Ticket" form at route `/new-ticket`. This page will present a MudBlazor-based form with input fields matching the `CreateTicketRequestDto` API contract: Name (required, max 200 chars), Description (optional), ImplementationSteps (list of step content strings), ValidationSteps (list of step content strings), and DependsOnIds (list of existing ticket IDs). This ticket establishes only the page structure and form fields — it does not implement validation logic, dynamic step addition/removal, or API submission handling (those are covered in PH13-T02 through PH13-T05).

The form will use a standard Blazor `EditForm` bound to a local model matching the shape of `CreateTicketRequestDto`, wrapped with MudBlazor components (`MudTextField`, `MudTextArea`) for each field. The page will be registered in the router via the `@page "/new-ticket"` directive, and will use the existing `MainLayout` for consistent navigation chrome (top menu bar, side nav).

**In Scope:**
- Create `NewTicket.razor` file at `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` with route `/new-ticket`
- Define a local model class matching the fields of `CreateTicketRequestDto` (Name, Description, ImplementationSteps, ValidationSteps, DependsOnIds)
- Add MudBlazor form fields: Name (`MudTextField`), Description (`MudTextArea`), placeholder sections for ImplementationSteps and ValidationSteps (static single-step inputs — dynamic add/remove is PH13-T03), and a placeholder for dependency selection (PH13-T04)
- Register the page route in `App.razor` router assembly automatically via the `@page` directive
- Ensure the page renders correctly within the existing `MainLayout` with top menu and side navigation

**Out of Scope:**
- Client-side form validation logic (PH13-T02)
- Dynamic step addition/removal for ImplementationSteps and ValidationSteps (PH13-T03)
- Dependency selection dropdown populated from API (PH13-T04)
- Form submission handler that calls the Create API endpoint (PH13-T05)
- Toast notifications / snackbar service (PH14-T01)

## Implementation Steps

### Phase 1: Create NewTicket.razor Page File and Route

- Step 1. Create a new Razor component file at `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`. Add the page directive `@page "/new-ticket"` at the top to register this route with the Blazor router. The existing `App.razor` uses `<Router AppAssembly="@typeof(App).Assembly">`, which auto-discovers pages via the `@page` directive, so no manual route registration is needed.

```razor
@page "/new-ticket"
```

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 2: Define Local Form Model in NewTicket.razor Code Block

- Step 2. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, define a local model class that mirrors the shape of the API's `CreateTicketRequestDto`. This model will be bound to the form via `EditForm Model="@_model"`. Use simple property types — data annotations for validation are added in PH13-T02.

```csharp
@code {
    private NewTicketModel _model = new();

    public class NewTicketModel
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public List<string> ImplementationSteps { get; set; } = new() { string.Empty };
        public List<string> ValidationSteps { get; set; } = new();
        public List<int> DependsOnIds { get; set; } = new();
    }
}
```

The `ImplementationSteps` list is initialized with one empty entry as a placeholder — the user will type into this field. Dynamic add/remove of steps is implemented in PH13-T03. The `ValidationSteps` and `DependsOnIds` lists start empty, as those features are added later.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Add EditForm with MudBlazor Input Fields for Name and Description

- Step 3. In the markup section of `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add an `<EditForm>` wrapping a `<MudForm>` with the model bound via `Model="@_model"`. Inside, use a `<MudGrid>` to lay out the form fields. Add a `MudTextField` for Name and a `MudTextArea` for Description, each with appropriate labels and two-way binding using `@bind-Value` and `For` expressions.

```razor
<EditForm Model="@_model">
    <MudForm Model="@_model">
        <MudGrid>
            <MudItem xs="12">
                <MudTextField @bind-Value="_model.Name" 
                              For="@(() => _model.Name)" 
                              Label="Name" 
                              HelperText="Required, max 200 characters" />
            </MudItem>
            <MudItem xs="12">
                <MudTextArea @bind-Value="_model.Description" 
                             For="@(() => _model.Description)" 
                             Label="Description" 
                             Rows="4" />
            </MudItem>
        </MudGrid>
    </MudForm>
</EditForm>
```

The `For` expression enables built-in validation integration (used in PH13-T02). The `HelperText` on Name provides a hint about the max length constraint. Rows="4" on MudTextArea gives adequate space for description text without overwhelming the form.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Add Placeholder Input Fields for ImplementationSteps and ValidationSteps

- Step 4. Below the Description field in `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add placeholder input sections for Implementation Steps and Validation Steps. Use a single `MudTextArea` per section as a starting point — these will be replaced with dynamic multi-step inputs in PH13-T03. Add clear section headings using `MudText` components.

```razor
            <MudItem xs="12">
                <MudDivider />
                <MudText Typo="Typo.h6" Class="mt-4 mb-2">Implementation Steps</MudText>
                <MudTextArea @bind-Value="_model.ImplementationSteps[0]" 
                             Label="Step Content" 
                             Rows="3" 
                             HelperText="Additional steps can be added during form validation (Phase 13-T03)" />
            </MudItem>
            <MudItem xs="12">
                <MudDivider />
                <MudText Typo="Typo.h6" Class="mt-4 mb-2">Validation Steps</MudText>
                <MudTextArea @bind-Value="_model.ValidationSteps[0]" 
                             Label="Step Content" 
                             Rows="3" 
                             HelperText="Additional steps can be added during form validation (Phase 13-T03)" />
            </MudItem>
```

Note: The binding `_model.ImplementationSteps[0]` works because the model initializes with one empty entry. This is a temporary placeholder — PH13-T03 will replace this with proper dynamic step management using indexed MudTextFields or nested MudForm components per step.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 5: Add Placeholder Section for Dependencies Selection

- Step 5. Below the Validation Steps section in `SimpleTicketSystem.Frontend/Pages/NewTicket.razor`, add a placeholder area for dependency selection. Since PH13-T04 will implement the actual dropdown populated from API data, this step only adds a visual placeholder with a heading and informational text indicating that dependency selection will be available after implementation.

```razor
            <MudItem xs="12">
                <MudDivider />
                <MudText Typo="Typo.h6" Class="mt-4 mb-2">Dependencies</MudText>
                <MudAlert Variant="Variant.Outlined" Color="Color.Info">
                    Dependency selection will be available after implementation (Phase 13-T04).
                </MudAlert>
            </MudItem>
```

This placeholder ensures the form structure is complete and visually coherent, while clearly indicating to users that this section is not yet functional. It also serves as a visual anchor for where PH13-T04 will inject the multi-select dropdown component.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 6: Verify Build Compiles Cleanly

- Step 6. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `NewTicket.razor` compiles correctly with: (a) the `@page "/new-ticket"` directive, (b) the `EditForm` / `MudForm` structure with model binding, (c) MudBlazor components (`MudTextField`, `MudTextArea`, `MudGrid`, `MudItem`, `MudText`, `MudDivider`, `MudAlert`) resolving correctly, (d) the local `NewTicketModel` class in the `@code` block.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 7: Verify Page Renders Correctly at Runtime

- Step 7. Start the AppHost and navigate to `/new-ticket` to visually verify the page structure renders correctly. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to the Frontend URL (check console output or Aspire Dashboard for the assigned port) followed by `/new-ticket`. Verify:

1. The page loads without errors within the `MainLayout` (top menu bar and side nav are visible)
2. The form displays with labeled fields for Name, Description, Implementation Steps, Validation Steps, and Dependencies
3. The Name field shows a text input with helper text about max length
4. The Description field shows a multi-line text area
5. The Implementation Steps section has a text area with placeholder step content
6. The Validation Steps section has a text area
7. The Dependencies section shows the informational alert placeholder
8. Clicking "New Ticket" in the side navigation menu (added in PH12-T02) navigates to this page

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/new-ticket`, and verify the form renders with all expected fields (Name, Description, Implementation Steps, Validation Steps, Dependencies) within the MainLayout
- Verification Step 3. Verify that clicking "New Ticket" in the side navigation menu navigates to the NewTicket page at `/new-ticket`
- Verification Step 4. Inspect `SimpleTicketSystem.Frontend/Pages/NewTicket.razor` and confirm it contains: (a) `@page "/new-ticket"` directive, (b) EditForm with MudForm binding to `_model`, (c) all required input fields with labels and two-way data binding

## Depends On
PH12-T08 (Implement Empty State Message — completes the Overview page layout including side navigation menu with link to `/new-ticket` route established in PH12-T02)

## References
- [MudBlazor Form Documentation](https://mudblazor.com/components/form) — MudForm component reference for model binding, validation integration, and form structure
- [MudBlazor TextField Documentation](https://mudblazor.com/components/text-field) — MudTextField with label, helper text, and two-way binding patterns
- [MudBlazor Grid Documentation](https://mudblazor.com/features/grid) — MudGrid / MudItem for responsive form layout
- [MudBlazor TextArea Documentation](https://mudblazor.com/components/text-area) — MudTextArea for multi-line input fields
- [SDS Section 4 - Frontend](system_design_specification.md#4-frontend-overview-page) — New Ticket page design expectations from the system specification
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T01 is the first ticket in the CRUD pages feature set
- Consideration: The local `NewTicketModel` class intentionally mirrors but does not reuse the API's `CreateTicketRequestDto` directly. This separation prevents tight coupling between frontend and backend DTOs, allowing independent evolution of each layer. The model will be mapped to the API DTO at submission time (PH13-T05).
- Evaluation: `EditForm` + `MudForm` was chosen over plain HTML forms because EditForm provides built-in model binding with validation context that integrates seamlessly with MudBlazor's `For` expressions. This enables incremental addition of validation rules in PH13-T02 without restructuring the form markup.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, ASP.NET Core, Razor Components
