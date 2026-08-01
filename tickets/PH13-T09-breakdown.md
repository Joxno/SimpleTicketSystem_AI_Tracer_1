# Add Delete Confirmation Dialog in Overview Table

## Ticket ID
PH13-T09

## Ticket Title
Add Per-Row Delete Button with MudBlazor Confirmation Dialog to Overview Table, Calling DELETE /api/tickets/{id} on Confirm

## Description & Scope

Add a delete action button to each row of the ticket table in `Overview.razor` that triggers a MudBlazor confirmation dialog before calling the backend DELETE /api/tickets/{id} endpoint via `TicketApiClient.DeleteAsync()`. On successful deletion, refresh the ticket list to remove the deleted item from the table view. On failure (e.g., ticket has dependents), display an error message and keep the ticket in the list.

This ticket completes the CRUD cycle for tickets by adding the delete operation to the Overview page. The confirmation dialog prevents accidental deletions — a critical UX safeguard since deletion is irreversible and blocked when other tickets depend on the target ticket (server-side validation from PH6-T08).

**In Scope:**
- Add an "Actions" column header (`<MudTh>`) to the existing MudTable in `Overview.razor`
- Add a delete button (`MudButton`) per row inside `<RowTemplate>` with icon and tooltip
- Inject `IDialogService` for confirmation dialog display
- Implement async method `DeleteTicketAsync(int ticketId)` that: (a) shows confirmation dialog, (b) on confirm calls API DELETE endpoint, (c) refreshes ticket list on success, (d) shows error snackbar on failure
- Refresh the ticket table after successful deletion by re-calling `LoadTicketsAsync()` or removing from `_tickets` locally and re-rendering
- Handle server-side rejection (e.g., dependents exist — 400 ProblemDetails) with user-friendly error message

**Out of Scope:**
- Toast notification helper methods (PH14-T01/PH14-T02 — this ticket uses `ISnackbar` directly)
- Global error boundary component (PH14-T03)
- Status color coding / badges (PH14-T04)
- Loading spinners for async operations (PH14-T05)
- Backend API changes — the DELETE endpoint is already implemented in PH7-T07

## Implementation Steps

### Phase 1: Add Service Injections to Overview.razor

- Step 1. At the top of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add an `@inject` directive for MudBlazor's dialog service after the existing `@inject` directives (for `ITicketApiClient`). This enables confirmation dialogs:

```razor
@inject IDialogService DialogService
```

The `IDialogService` is registered by MudBlazor's DI setup in `Program.cs`. The `<MudDialogProvider />` component was added to `App.razor` or `MainLayout.razor`, so dialog rendering infrastructure is already in place.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 2: Add Delete Action Column Header to MudTable

- Step 2. In the `<HeaderContent>` block of the `<MudTable>` in `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add a new `<MudTh>` element for an "Actions" column as the rightmost header. Insert it after the existing headers:

```razor
<HeaderContent>
    <MudTh Style="width: 60px;">Id</MudTh>
    <MudTh Style="width: 120px;">Status</MudTh>
    <MudTh>Name</MudTh>
    <MudTh>Description</MudTh>
    <MudTh Style="width: 100px; text-align: center;">Dependencies</MudTh>
    <MudTh Style="width: 80px; text-align: center;">Actions</MudTh>
</HeaderContent>
```

The new header column is fixed-width (80px) with centered text to accommodate the delete icon button. This width provides enough space for a single action button while keeping the table compact.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 3: Add Delete Button in Row Template

- Step 3. In the `<RowTemplate>` block of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add a new `<MudTd>` cell that renders a delete icon button. Insert it after the Dependencies cell (added in PH12-T07):

```razor
<MudTd DataLabel="Actions" Style="text-align: center;">
    <MudTooltip Text="Delete this ticket" Placement="Placement.Top">
        <MudButton Icon="@Icons.Material.Filled.Delete"
                   Color="Color.Error"
                   Variant="Variant.Text"
                   Size="Size.Small"
                   OnClick="(() => DeleteTicketAsync(context.Id))" />
    </MudTooltip>
</MudTd>
```

The delete button uses:
- `Icons.Material.Filled.Delete` — a trash can icon for clear visual affordance
- `Color.Error` — red color to signal destructive action
- `Variant.Text` — minimal styling without background fill, keeping the table clean
- `Size.Small` — compact size matching the row height
- `OnClick="(() => DeleteTicketAsync(context.Id))"` — lambda capture of `context.Id` ensures the correct ticket ID is passed. The double-parentheses pattern `(() => ...)` is required in Blazor to defer evaluation until click time, avoiding a common pitfall where all buttons share the last item's ID.

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project

### Phase 4: Implement DeleteTicketAsync Method with Confirmation Dialog

- Step 4. In the `@code` block of `SimpleTicketSystem.Frontend/Pages/Overview.razor`, add an async method `DeleteTicketAsync(int ticketId)` that orchestrates the confirmation dialog and API call. Insert this method after the existing helper methods:

```csharp
    private async Task DeleteTicketAsync(int ticketId)
    {
        var parameters = new DialogParameters
        {
            [nameof(MudDialog.TitleContent)] = (RenderFragment<MudDialog>)(b =>
            {
                b.AddContent(0, $"Delete Ticket #{ticketId}?");
            }),
            [nameof(MudDialog.DialogContent)] = (RenderFragment<MudDialog>)(b =>
            {
                b.AddContent(0, "This action cannot be undone. If other tickets depend on this one, deletion will be blocked.");
            })
        };

        var options = new DialogOptions
        {
            CloseOnEscapeKey = true,
            CloseButton = true
        };

        var dialog = await DialogService.ShowAsync<MudDialog>("Delete Ticket", parameters, options);

        var result = await dialog.Result;
        if (result.Canceled)
            return; // User declined — do nothing

        try
        {
            await TicketApiClient.DeleteAsync(ticketId);

            // Remove from local list and refresh table
            _tickets.RemoveAll(t => t.Id == ticketId);
            Snackbar.Add("Ticket deleted successfully.", Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Failed to delete ticket: {ex.Message}", Severity.Error);
        }
    }
```

The method follows this flow:
1. **Show confirmation dialog** — Uses `DialogService.ShowAsync<MudDialog>()` with a title and warning message about irreversibility and dependency blocking
2. **Check user response** — If `result.Canceled` is true (user clicked Cancel or pressed Escape), return without making an API call
3. **Call DELETE endpoint** — On confirm, call `TicketApiClient.DeleteAsync(ticketId)` which issues a DELETE /api/tickets/{id} request
4. **Optimistic update on success** — Remove the ticket from `_tickets` locally for immediate UI feedback, then show a success snackbar toast
5. **Error handling** — If the API returns an error (e.g., 400 because dependents exist), catch the exception and display the error message in a snackbar toast

- Relevant Skills: csharp-code-style, setup-blazor-wasm-project, best-practices-blazor-wasm-api-backend

### Phase 5: Verify Build Compiles Cleanly

- Step 5. Build the solution to confirm all changes compile without errors. Run from solution root:

```bash
dotnet build SimpleTicketSystem.sln
```

Verify zero compilation errors across all projects. Specifically check that `Overview.razor` compiles correctly with: (a) the `@inject IDialogService DialogService` directive, (b) the new "Actions" column header in `<HeaderContent>`, (c) the delete button in `<RowTemplate>` using `Icons.Material.Filled.Delete`, (d) the async `DeleteTicketAsync(int ticketId)` method with dialog parameters, result checking, API call, optimistic update, and error handling.

- Relevant Skills: setup-dotnet-project, csharp-code-style

### Phase 6: Verify Runtime Delete Flow at End-to-End Level

- Step 6. Start the AppHost and test the complete delete flow through the Blazor UI. Run from solution root:

```bash
dotnet run --project SimpleTicketSystem.AppHost
```

Navigate to `/` (Overview page) and perform the following verification steps:

1. **Confirmation dialog appears** — click a delete button on any ticket row; verify a modal dialog appears with title "Delete Ticket" and warning text about irreversibility
2. **Cancel works** — click Cancel or press Escape in the dialog; verify no API call is made (check browser DevTools Network tab for absence of DELETE request) and the ticket remains in the table
3. **Confirm deletes successfully** — click OK/Confirm on a ticket with no dependents; verify: (a) the ticket disappears from the table immediately, (b) a green success snackbar toast appears saying "Ticket deleted successfully."
4. **Dependent rejection handled** — create two tickets where Ticket B depends on Ticket A (via API or NewTicket form), then try to delete Ticket A via the Overview button; verify: (a) the confirmation dialog shows, (b) after confirming, deletion is rejected by the server (400 ProblemDetails from PH7-T07), (c) a red error snackbar toast appears with the rejection message, (d) Ticket A remains in the table
5. **Not-found handling** — manually delete a ticket via Swagger/API first, then try to delete it again from the UI; verify an appropriate error is shown rather than a crash

- Relevant Skills: setup-dotnet-project, csharp-code-style, troubleshooting-blazor-wasm

## Verification

- Verification Step 1. Run `dotnet build SimpleTicketSystem.sln` and confirm zero compilation errors across all projects
- Verification Step 2. Inspect `SimpleTicketSystem.Frontend/Pages/Overview.razor` — verify it contains: (a) `@inject IDialogService DialogService`, (b) an "Actions" column header in `<HeaderContent>`, (c) a delete button with `Icons.Material.Filled.Delete` inside `<RowTemplate>` using lambda capture pattern `(() => DeleteTicketAsync(context.Id))`, (d) async method `DeleteTicketAsync(int ticketId)` with confirmation dialog, result checking, API call, optimistic update, and error handling
- Verification Step 3. Start AppHost via `dotnet run --project SimpleTicketSystem.AppHost`, navigate to `/`, click a delete button — verify: (a) confirmation dialog appears with appropriate warning text, (b) Cancel dismisses without API call, (c) Confirm on a ticket with no dependents removes it from the table and shows success toast
- Verification Step 4. Create two tickets where one depends on another, then attempt to delete the depended-upon ticket — verify: (a) server rejects with 400 ProblemDetails, (b) error snackbar appears with rejection message, (c) ticket remains in the table (not removed optimistically since API call failed)
- Verification Step 5. Verify that clicking Cancel or pressing Escape on the confirmation dialog does not trigger a DELETE request to `/api/tickets/{id}` — check browser DevTools Network tab for absence of the request

## Depends On
PH13-T08 (Implement Update Submission Handler in EditTicket.razor — completes the edit flow; PH13-T09 adds delete capability to Overview table which is built on top of the existing table structure from PH12-T04 through PH12-T08), PH12-T07 (Display Dependency Indicators in Ticket Table — establishes the current table layout including dependency column that the Actions column follows)

## References
- [MudBlazor Dialog Documentation](https://mudblazor.com/components/dialog) — IDialogService, ShowAsync, DialogParameters, DialogOptions, and result handling with DialogResult.Canceled
- [MudBlazor Button Icons](https://mudblazor.com/components/button) — Icon buttons using Material Design icons; `Icons.Material.Filled.Delete` for trash/delete icon
- [Blazor RowTemplate Lambda Capture](https://learn.microsoft.com/aspnet/core/blazor/components/render-trees#event-handlers-in-loops) — Common pitfall: event handlers in loops capture the last iteration value unless deferred with `(() => ...)` lambda pattern
- [SDS Section 6.1 - API Endpoints](system_design_specification.md#6-api-endpoints) — DELETE /api/tickets/{id} endpoint contract; returns 204 on success, 404 if not found, 400 ProblemDetails if dependents exist
- [Implementation Plan Phase 13](implementation_plan.md#phase-13-blazor-frontend---ticket-crud-pages) — PH13-T09 adds delete confirmation dialog to Overview table
- Consideration: The delete button uses `Variant.Text` (not `Variant.Filled`) to avoid visual clutter in the table. A red icon with text variant is sufficient for signaling a destructive action without overwhelming the row layout. If accessibility concerns arise, consider adding an aria-label or switching to Filled variant.
- Consideration: Optimistic UI update (`_tickets.RemoveAll(...)`) is applied only after successful API response (inside the `try` block). This ensures that if the server rejects the deletion (e.g., dependents exist), the ticket remains visible in the table — providing accurate state reflection without requiring a full re-fetch.
- Evaluation: Using `DialogService.ShowAsync<MudDialog>()` with inline parameters was chosen over creating a dedicated dialog component file because this is a simple confirmation dialog with static text. A separate component would add unnecessary complexity for a single-use confirmation flow. If multiple distinct dialogs are needed in the future, extracting to reusable components becomes worthwhile.

## Technology
C#, .NET 10, Blazor WebAssembly, MudBlazor, MudDialog, IDialogService, MudTable, Icons.Material.Filled.Delete, ASP.NET Core, HttpClient, ProblemDetails
