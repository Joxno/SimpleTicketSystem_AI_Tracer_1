namespace SimpleTicketSystem.Frontend.Services;

public sealed class AppState
{
    public string? StatusFilter { get; set; }
    public string? SearchTerm { get; set; }
    public int? SelectedTicketId { get; set; }
}
