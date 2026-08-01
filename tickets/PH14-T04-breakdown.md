# Style Status Badges with Color Coding

## Ticket ID
PH14-T04

## Ticket Title
Style Status Badges with Color Coding for Ticket Status Values in Blazor Frontend

## Description & Scope

Create a reusable status badge component and color-mapping utility that applies distinct MudBlazer colors to each ticket status value. The mapping follows the specification: **Draft=gray** (`Color.Default`), **Ready=blue** (`Color.Info`), **InProgress=orange** (`Color.Warning`), **Completed=green** (`Color.Success`). This component will be consumed by the Overview table (PH12-T04), ticket forms (PH13-T01, PH13-T06), and any other UI surface that displays ticket status.

**In Scope:**
- Create a `StatusBadge` reusable Razor component at `SimpleTicketSystem.Frontend/Components/StatusBadge.razor` using `MudChip` with color mapped from the status string
- Create a helper class `StatusColorMapper` in `SimpleTicketSystem.Frontend/Services/StatusColorMapper.cs` that maps status strings to `MudBlazor.Color` enum values
- Add global using directive for the components namespace in `_Imports.razor`
- Verify build compiles cleanly and status badges render with correct colors at runtime

**Out of Scope:**
- Modifying existing pages (Overview, NewTicket, EditTicket) — those tickets will consume `StatusBadge` independently
- Adding new status values beyond Draft/Ready/InProgress/Completed
- Custom CSS overrides for badge styling beyond MudBlazor's built-in color system

## Implementation Steps

### Phase 1: Create StatusColorMapper Helper Class

- Step 1. Create a new file at `SimpleTicketSystem.Frontend/Services/StatusColorMapper.cs`. Define a static helper class that maps ticket status strings to the corresponding `MudBlazor.Color` enum value. Use a dictionary-based lookup for clean, maintainable mapping that can be extended if new statuses are added later.

```csharp
using MudBlazor;

namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Maps ticket status strings to MudBlazor Color values for visual badge rendering.
/// </summary>
public static class StatusColorMapper
{
    private static readonly Dictionary<string, Color> _statusColors = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Draft", Color.Default },
        { "Ready", Color.Info },
        { "InProgress", Color.Warning },
        { "Completed", Color.Success }
    };

    /// <summary>
    /// Gets the MudBlazor color for a given ticket status. Returns <see cref="Color.Default"/> for unknown statuses.
    /// </summary>
    public static Color GetColorForStatus(string status)
    {
        return _statusColors.TryGetValue(status, out var color) ? color : Color.Default;
    }
}
```

The mapping uses `StringComparer.OrdinalIgnoreCase` so that status values from the API (which may vary in casing) are matched correctly. Unknown statuses fall back to `Color.Default` (gray) rather than throwing an exception, ensuring forward compatibility with new status values added via configuration changes.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 2: Create StatusBadge Reusable Component

- Step 2. Create a new file at `SimpleTicketSystem.Frontend/Components/StatusBadge.razor`. Define a Razor component that accepts a `Status` parameter and renders a `MudChip` with the mapped color. Use `Variant.Filled` for solid background coloring so status is immediately visible in table rows and forms.

```razor
@using SimpleTicketSystem.Frontend.Services

<MudChip T="string" Text="@Status" Color="@_color" Variant="Variant.Filled" Size="Size.Small" Label="true">
</MudChip>

@code {
    [Parameter]
    public string Status { get; set; } = string.Empty;

    private Color _color = Color.Default;

    protected override void OnParametersSet()
    {
        _color = StatusColorMapper.GetColorForStatus(Status);
    }
}
```

The component uses `OnParametersSet` to recalculate the color whenever the `Status` parameter changes, supporting re-rendering scenarios in Blazor. The `Label="true"` parameter applies rounded corners per MudBlazor theme, and `Size.Small` keeps badges compact for table display. `Variant.Filled` provides a solid colored background with contrasting text for maximum visual distinction.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Add Using Directive for Components Namespace in _Imports.razor

- Step 3. Open `SimpleTicketSystem.Frontend/_Imports.razor` and add a using directive for the components namespace so that `<StatusBadge>` can be referenced by its short name without fully qualified names in page files. Append this line:

```razor
@using SimpleTicketSystem.Frontend.Components
```

- Relevant Skills: setup-blazor-wasm-project, csharp-code-style

### Phase 4: Verify Build Compiles Cleanly

- Step 4. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that: (a) `StatusColorMapper.cs` compiles with correct using directive for `MudBlazor`, (b) `StatusBadge.razor` resolves the `[Parameter]` attribute from `Microsoft.AspNetCore.Components`, (c) `_Imports.razor` provides the namespace import so `<StatusBadge>` is resolvable, (d) the MudBlazor NuGet package is present in the Frontend project (from PH11-T01).

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 5: Create Temporary Test Page for Runtime Verification

- Step 5. Create a temporary test page at `SimpleTicketSystem.Frontend/Pages/StatusBadgeTest.razor` to verify that each status renders with the correct color. This is a development-only verification step — remove this file after confirming badges render correctly.

```razor
@page "/status-badge-test"

<PageTitle>Status Badge Test</PageTitle>

<h1>Status Badge Color Verification</h1>

<MudText Typo="Typo.h6">Expected: Draft=gray, Ready=blue, InProgress=orange, Completed=green</MudText>
<MudGrid>
    <MudItem>
        <StatusBadge Status="Draft" />
        <MudText>Draft (should be gray)</MudText>
    </MudItem>
    <MudItem>
        <StatusBadge Status="Ready" />
        <MudText>Ready (should be blue)</MudText>
    </MudItem>
    <MudItem>
        <StatusBadge Status="InProgress" />
        <MudText>InProgress (should be orange)</MudText>
    </MudItem>
    <MudItem>
        <StatusBadge Status="Completed" />
        <MudText>Completed (should be green)</MudText>
    </MudItem>
</MudGrid>

<MudDivider Class="my-4" />

<h3>Edge Case: Unknown Status</h3>
<StatusBadge Status="UnknownStatus" />
<MudText>Should fall back to gray (Color.Default)</MudText>
```

Start the AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/status-badge-test` in the browser, and verify:

1. **Draft** badge renders with a gray/neutral background color (`Color.Default`)
2. **Ready** badge renders with a blue background color (`Color.Info`)
3. **InProgress** badge renders with an orange/yellow background color (`Color.Warning`)
4. **Completed** badge renders with a green background color (`Color.Success`)
5. An unknown status like "UnknownStatus" falls back to gray without crashing

After verification, delete `SimpleTicketSystem.Frontend/Pages/StatusBadgeTest.razor`.

- Relevant Skills: setup-dotnet-project, csharp-code-style

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Services/StatusColorMapper.cs` and confirm it: (a) defines a static class with a dictionary mapping status strings to `MudBlazor.Color`, (b) uses `StringComparer.OrdinalIgnoreCase` for case-insensitive matching, (c) returns `Color.Default` as fallback for unknown statuses
- Verification Step 3. Inspect `SimpleTicketSystem.Frontend/Components/StatusBadge.razor` and confirm it: (a) accepts a `[Parameter] string Status`, (b) renders `<MudChip>` with mapped color, `Variant.Filled`, `Size.Small`, and `Label="true"`, (c) recalculates color in `OnParametersSet`
- Verification Step 4. Inspect `SimpleTicketSystem.Frontend/_Imports.razor` and confirm it contains `@using SimpleTicketSystem.Frontend.Components`
- Verification Step 5. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to the test page, and visually verify each status badge renders with the correct color: Draft=gray, Ready=blue, InProgress=orange, Completed=green; unknown statuses fall back to gray

## Depends On
PH14-T03 (Global Error Boundary — ensures error handling is in place before adding new components), PH11-T01 (MudBlazor NuGet package installed)

## References
- [MudBlazor Chip Documentation](https://mudblazor.com/components/chip) - Component used for status badge rendering with color, variant, and size options
- [MudBlazor Color Enum](https://mudblazor.com/features/styling#color-palette) - Available color values in MudBlazor; mapping: Default=gray, Info=blue, Warning=orange/yellow, Success=green
- Consideration: Status values are config-driven (from `appsettings.json` TicketWorkflow.ValidStatuses), not hardcoded enums. The mapper uses string-based lookup so it stays compatible with configuration changes without recompilation.
- Consideration: Using `OnParametersSet` in the component ensures color recalculates on re-render, which is important when status values change dynamically (e.g., after a status transition via API call).
- Evaluation: `MudChip` was chosen over custom CSS classes because it provides built-in theming support, consistent sizing, and integrates with MudBlazor's design system. A dedicated component (`StatusBadge`) rather than inline color logic ensures single-source-of-truth for the color mapping across all pages.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, Razor Components
