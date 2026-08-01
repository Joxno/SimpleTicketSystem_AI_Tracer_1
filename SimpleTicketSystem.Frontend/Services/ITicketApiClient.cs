namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Abstraction over HTTP calls to the backend ticket API.
/// </summary>
public interface ITicketApiClient
{
    /// <summary>Get all tickets, optionally filtered by status and/or search term.</summary>
    Task<List<SummaryTicketDto>> GetAllAsync(string? Status = null, string? Search = null);

    /// <summary>Search tickets by keyword across Name and Description fields.</summary>
    Task<List<SummaryTicketDto>> SearchAsync(string Query, string? Status = null);

    /// <summary>Get full ticket detail including steps and audit timestamps.</summary>
    Task<TicketDetailDto?> GetByIdAsync(int Id);

    /// <summary>Create a new ticket with the provided details.</summary>
    Task<TicketDetailDto> CreateAsync(CreateTicketRequestDto Request);

    /// <summary>Partially update an existing ticket. Only provided fields are modified.</summary>
    Task<TicketDetailDto> UpdateAsync(int Id, UpdateTicketRequestDto Request);

    /// <summary>Delete a ticket by ID. Fails if other tickets depend on it.</summary>
    Task<bool> DeleteAsync(int Id);

    /// <summary>Change the status of an existing ticket (config-driven validation on server).</summary>
    Task<TicketDetailDto> ChangeStatusAsync(int Id, string NewStatus);
}
