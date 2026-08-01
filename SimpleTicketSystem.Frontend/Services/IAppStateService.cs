using System;

namespace SimpleTicketSystem.Frontend.Services;

public interface IAppStateService
{
    AppState State { get; }
    event EventHandler? OnStateChange;
    void SetStatusFilter(string? Status);
    void SetSearchTerm(string? SearchTerm);
    void SetSelectedTicketId(int? TicketId);
    Task InitializeFromUrlAsync();
}
