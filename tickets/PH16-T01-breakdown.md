# Add Edit Button to Overview Table Actions Column

## Ticket ID
PH16-T01

## Ticket Title
Add Edit button in Overview table Actions column

## Description & Scope
The Overview page displays a ticket table with an Actions column that currently only contains a Delete button. There is no visible way for users to navigate to the EditTicket page (`/tickets/{id:int}/edit`) other than manually typing or bookmarking the URL. This ticket adds an Edit button alongside the existing Delete button in the Actions column so users can click through to edit any ticket directly from the Overview page.

Out of scope: Changing the layout, styling, or behavior of the EditTicket page itself. Only the navigation entry point is added.

## Implementation Steps

### Phase 1: Add Edit Button to Overview Table

- Step 1. In `SimpleTicketSystem.Frontend/Pages/Overview.razor`, locate the Actions column `<MudTd>` block at line 95 inside the `<RowTemplate>`. Currently it contains only a Delete button wrapped in a `<MudTooltip>`.
- Relevant Skills: csharp-code-style

- Step 2. Add an Edit button (`<MudButton>`) alongside the existing Delete button within the same `<MudTd DataLabel="Actions">` block at line 95. The new button must:
  - Use `Href="@($"tickets/{context.Id}/edit")"` for client-side Blazor routing (no `NavigationManager` needed).
  - Display a pencil/edit icon via `StartIcon="@Icons.Material.Filled.Edit"`.
  - Use `Color="Color.Primary"`, `Variant="Variant.Text"`, `Size="Size.Small"`.
  - Be wrapped in `<MudTooltip Text="Edit this ticket" Placement="Placement.Top">`.
  - Place the Edit button before the Delete button so edit appears first in the actions cell.

- Step 3. Optionally adjust the Actions column header width in `<HeaderContent>` (line 71) from `Style="width: 80px;"` to `Style="width: 120px;"` to accommodate two icon buttons side by side, if visual testing shows crowding.
- Relevant Skills: csharp-code-style

## Verification

- Verification Step 1. Run the frontend with `dotnet run --project SimpleTicketSystem.Frontend` and navigate to the Overview page (`/`).
- Verification Step 2. Confirm that each row in the ticket table displays two buttons in the Actions column: an Edit button (pencil icon) and a Delete button (trash icon).
- Verification Step 3. Click the Edit button on any ticket row and verify navigation to `/tickets/{id}/edit` with the correct ticket pre-loaded for editing.
- Verification Step 4. Verify that the existing Delete button still functions correctly after the change.

## Depends On
None

## References
- [EditTicket route](SimpleTicketSystem.Frontend/Pages/EditTicket.razor:1) - Route defined as `/tickets/{id:int}/edit`
- [Overview Actions column](SimpleTicketSystem.Frontend/Pages/Overview.razor:95) - Current Actions `<MudTd>` block to modify
- Consideration: Using `Href` on `<MudButton>` is preferred over programmatic navigation via `NavigationManager.NavigateTo()` for simple page transitions in Blazor WebAssembly, as it preserves browser history and enables back/forward navigation.

## Technology
C#, .NET, Blazor WebAssembly, MudBlazor, Razor Components
