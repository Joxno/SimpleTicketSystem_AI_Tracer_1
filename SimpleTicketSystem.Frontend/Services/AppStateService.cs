using Microsoft.AspNetCore.Components;
using System.Globalization;
using System.Web;

namespace SimpleTicketSystem.Frontend.Services;

public sealed class AppStateService : IAppStateService
{
    private readonly NavigationManager m_NavigationManager;
    private readonly AppState m_State = new();

    public AppState State => m_State;

    public event EventHandler? OnStateChange;

    public AppStateService(NavigationManager NavigationManager)
    {
        m_NavigationManager = NavigationManager;
    }

    public Task InitializeFromUrlAsync()
    {
        var t_Uri = new Uri(m_NavigationManager.Uri);
        var t_Query = HttpUtility.ParseQueryString(t_Uri.Query);

        m_State.StatusFilter = t_Query["status"] ?? null;
        m_State.SearchTerm = string.IsNullOrWhiteSpace(t_Query["search"]) ? null : t_Query["search"];
        m_State.SelectedTicketId = int.TryParse(t_Query["ticketId"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var t_Id) ? t_Id : (int?)null;

        OnStateChange?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public void SetStatusFilter(string? Status)
    {
        m_State.StatusFilter = Status;
        _UpdateUrlParameters();
    }

    public void SetSearchTerm(string? SearchTerm)
    {
        m_State.SearchTerm = string.IsNullOrWhiteSpace(SearchTerm) ? null : SearchTerm;
        _UpdateUrlParameters();
    }

    public void SetSelectedTicketId(int? TicketId)
    {
        m_State.SelectedTicketId = TicketId;
        _UpdateUrlParameters();
    }

    private void _UpdateUrlParameters()
    {
        var t_BaseUri = new Uri(m_NavigationManager.Uri, UriKind.Absolute);
        var t_QueryCollection = HttpUtility.ParseQueryString(t_BaseUri.Query);

        if (!string.IsNullOrEmpty(m_State.StatusFilter))
            t_QueryCollection["status"] = m_State.StatusFilter;
        else
            t_QueryCollection.Remove("status");

        if (!string.IsNullOrEmpty(m_State.SearchTerm))
            t_QueryCollection["search"] = m_State.SearchTerm;
        else
            t_QueryCollection.Remove("search");

        if (m_State.SelectedTicketId.HasValue)
            t_QueryCollection["ticketId"] = m_State.SelectedTicketId.Value.ToString(CultureInfo.InvariantCulture);
        else
            t_QueryCollection.Remove("ticketId");

        var t_NewUri = t_BaseUri.GetLeftPart(UriPartial.Path);
        var t_QueryString = t_QueryCollection.ToString() ?? string.Empty;
        t_NewUri += t_QueryString.StartsWith('?') ? t_QueryString : "?" + t_QueryString;

        m_NavigationManager.NavigateTo(t_NewUri, forceLoad: false);
        OnStateChange?.Invoke(this, EventArgs.Empty);
    }
}
