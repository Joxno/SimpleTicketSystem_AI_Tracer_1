using SimpleTicketSystem.Api.Dtos;
using SimpleTicketSystem.Api.Models;

namespace SimpleTicketSystem.Api.Services;

public interface ITicketService
{
    /// <summary>
    /// Creates a new ticket with the specified details, including steps and dependencies.
    /// </summary>
    /// <param name="Request">The ticket creation request data.</param>
    /// <param name="Ct">Cancellation token.</param>
    /// <returns>The created ticket with assigned ID and audit timestamps.</returns>
    Task<TicketDetailDto> CreateTicketAsync(CreateTicketRequestDto Request, CancellationToken Ct = default);

    /// <summary>
    /// Partially updates an existing ticket. Only provided fields are modified; omitted fields retain their existing values.
    /// </summary>
    /// <param name="Id">The ID of the ticket to update.</param>
    /// <param name="Request">The partial update request data.</param>
    /// <param name="Ct">Cancellation token.</param>
    /// <returns>The updated ticket with refreshed audit timestamps.</returns>
    Task<TicketDetailDto> UpdateTicketAsync(int Id, UpdateTicketRequestDto Request, CancellationToken Ct = default);

    /// <summary>
    /// Deletes a ticket by ID. Rejects deletion if other tickets depend on this one.
    /// </summary>
    /// <param name="Id">The ID of the ticket to delete.</param>
    /// <param name="Ct">Cancellation token.</param>
    /// <returns>True if the ticket was deleted successfully, false if not found or has dependents.</returns>
    Task<bool> DeleteTicketAsync(int Id, CancellationToken Ct = default);

    /// <summary>
    /// Retrieves a ticket entity by ID, including all steps and dependencies.
    /// </summary>
    /// <param name="Id">The ID of the ticket to retrieve.</param>
    /// <param name="Ct">Cancellation token.</param>
    /// <returns>The ticket domain model, or null if not found.</returns>
    Task<Ticket?> GetByIdAsync(int Id, CancellationToken Ct = default);

    /// <summary>
    /// Retrieves a list of all tickets as summary data, optionally filtered by status or searched by keyword.
    /// </summary>
    /// <param name="Status">Optional status filter.</param>
    /// <param name="Search">Optional case-insensitive substring search across Name and Description fields.</param>
    /// <param name="Ct">Cancellation token.</param>
    /// <returns>Array of summary ticket data excluding step details.</returns>
    Task<SummaryTicketDto[]> GetAllAsync(string? Status = null, string? Search = null, CancellationToken Ct = default);

    /// <summary>
    /// Searches for tickets by keyword across Name and Description fields using case-insensitive substring matching.
    /// </summary>
    /// <param name="Query">The search term to match.</param>
    /// <param name="Ct">Cancellation token.</param>
    /// <returns>Array of summary ticket data for matching tickets.</returns>
    Task<SummaryTicketDto[]> SearchAsync(string Query, CancellationToken Ct = default);

    /// <summary>
    /// Changes the status of an existing ticket, validated against configured transition rules.
    /// </summary>
    /// <param name="Id">The ID of the ticket to update.</param>
    /// <param name="NewStatus">The target status value.</param>
    /// <param name="Ct">Cancellation token.</param>
    /// <returns>The updated ticket with new status and refreshed audit timestamps.</returns>
    Task<TicketDetailDto> ChangeStatusAsync(int Id, string NewStatus, CancellationToken Ct = default);
}
