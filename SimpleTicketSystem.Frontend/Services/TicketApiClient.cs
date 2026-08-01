using System.Net;
using System.Net.Http.Json;

namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// HTTP client service for communicating with the backend ticket API.
/// Uses IHttpClientFactory to get the configured "Api" named client.
/// </summary>
public sealed class TicketApiClient : ITicketApiClient
{
    private readonly IHttpClientFactory m_HttpClientFactory;
    private readonly LoadingStateService m_LoadState;

    public TicketApiClient(IHttpClientFactory HttpClientFactory, LoadingStateService LoadState)
    {
        m_HttpClientFactory = HttpClientFactory;
        m_LoadState = LoadState;
    }

    public async Task<List<SummaryTicketDto>> GetAllAsync(string? Status = null, string? Search = null)
    {
        m_LoadState.ListLoading = true;
        try
        {
            var t_Client = m_HttpClientFactory.CreateClient("Api");
            var t_QueryBuilder = new Dictionary<string, string>(StringComparer.Ordinal);

            if (!string.IsNullOrWhiteSpace(Status))
                t_QueryBuilder["status"] = Status;

            if (!string.IsNullOrWhiteSpace(Search))
                t_QueryBuilder["search"] = Search;

            var t_Url = "/api/tickets";
            if (t_QueryBuilder.Count > 0)
            {
                var t_QsParts = t_QueryBuilder.Select(KvP => $"{Uri.EscapeDataString(KvP.Key)}={Uri.EscapeDataString(KvP.Value)}");
                t_Url += $"?{string.Join("&", t_QsParts)}";
            }

            var t_Response = await t_Client.GetFromJsonAsync<List<SummaryTicketDto>>(t_Url);
            return t_Response ?? new();
        }
        finally
        {
            m_LoadState.ListLoading = false;
        }
    }

    public async Task<List<SummaryTicketDto>> SearchAsync(string Query, string? Status = null)
    {
        m_LoadState.SearchLoading = true;
        try
        {
            var t_Client = m_HttpClientFactory.CreateClient("Api");
            var t_QueryBuilder = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["search"] = Query
            };

            if (!string.IsNullOrWhiteSpace(Status))
            {
                t_QueryBuilder["status"] = Status;
            }

            var t_Url = "/api/tickets";
            var t_QsParts = t_QueryBuilder.Select(KvP => $"{Uri.EscapeDataString(KvP.Key)}={Uri.EscapeDataString(KvP.Value)}");
            var t_FullUrl = $"{t_Url}?{string.Join("&", t_QsParts)}";

            var t_Response = await t_Client.GetFromJsonAsync<List<SummaryTicketDto>>($"{t_FullUrl}");
            return t_Response ?? new();
        }
        finally
        {
            m_LoadState.SearchLoading = false;
        }
    }

    public async Task<TicketDetailDto?> GetByIdAsync(int Id)
    {
        var t_Client = m_HttpClientFactory.CreateClient("Api");
        var t_Response = await t_Client.GetAsync($"/api/tickets/{Id}");

        if (t_Response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        t_Response.EnsureSuccessStatusCode();
        return await t_Response.Content.ReadFromJsonAsync<TicketDetailDto>();
    }

    public async Task<TicketDetailDto> CreateAsync(CreateTicketRequestDto Request)
    {
        m_LoadState.CreateLoading = true;
        try
        {
            var t_Client = m_HttpClientFactory.CreateClient("Api");
            var t_Response = await t_Client.PostAsJsonAsync("/api/tickets", Request);
            t_Response.EnsureSuccessStatusCode();
            return (await t_Response.Content.ReadFromJsonAsync<TicketDetailDto>())!;
        }
        finally
        {
            m_LoadState.CreateLoading = false;
        }
    }

    public async Task<TicketDetailDto> UpdateAsync(int Id, UpdateTicketRequestDto Request)
    {
        m_LoadState.UpdateLoading = true;
        try
        {
            var t_Client = m_HttpClientFactory.CreateClient("Api");
            var t_Response = await t_Client.PutAsJsonAsync($"/api/tickets/{Id}", Request);
            t_Response.EnsureSuccessStatusCode();
            return (await t_Response.Content.ReadFromJsonAsync<TicketDetailDto>())!;
        }
        finally
        {
            m_LoadState.UpdateLoading = false;
        }
    }

    public async Task<bool> DeleteAsync(int Id)
    {
        m_LoadState.DeleteLoading = true;
        try
        {
            var t_Client = m_HttpClientFactory.CreateClient("Api");
            var t_Response = await t_Client.DeleteAsync($"/api/tickets/{Id}");
            if (t_Response.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            t_Response.EnsureSuccessStatusCode();
            return true;
        }
        finally
        {
            m_LoadState.DeleteLoading = false;
        }
    }

    public async Task<TicketDetailDto> ChangeStatusAsync(int Id, string NewStatus)
    {
        var t_Client = m_HttpClientFactory.CreateClient("Api");
        var t_Request = new UpdateTicketRequestDto { Status = NewStatus };
        var t_Response = await t_Client.PutAsJsonAsync($"/api/tickets/{Id}", t_Request);
        t_Response.EnsureSuccessStatusCode();
        return (await t_Response.Content.ReadFromJsonAsync<TicketDetailDto>())!;
    }
}
