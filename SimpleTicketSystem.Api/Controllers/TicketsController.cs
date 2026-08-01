using Microsoft.AspNetCore.Mvc;
using SimpleTicketSystem.Api.Dtos;
using SimpleTicketSystem.Api.Models;
using SimpleTicketSystem.Api.Services;

namespace SimpleTicketSystem.Api.Controllers;

/// <summary>
/// REST API controller for ticket CRUD operations at /api/tickets.
/// Provides endpoints for listing, creating, updating, deleting, and querying tickets.
/// </summary>
[ApiController]
[Route("api/tickets")]
public class TicketsController : ControllerBase
{
    private readonly ITicketService m_TicketService;

    /// <summary>
    /// Initializes a new instance of the <see cref="TicketsController"/> class.
    /// </summary>
    /// <param name="TicketService">The ticket service for business logic operations.</param>
    public TicketsController(ITicketService TicketService)
    {
        m_TicketService = TicketService;
    }

    /// <summary>
    /// GET /api/tickets — List all tickets, optionally filtered by status or searched by keyword.
    /// </summary>
    /// <param name="Status">Optional status filter (e.g., Draft, Ready, InProgress, Completed).</param>
    /// <param name="Search">Optional case-insensitive substring search across Name and Description fields.</param>
    /// <returns>Array of SummaryTicketDto objects representing the filtered/searched ticket list.</returns>
    [HttpGet]
    public async Task<ActionResult<List<SummaryTicketDto>>> GetTickets(
        [FromQuery] string? Status = null,
        [FromQuery] string? Search = null)
    {
        List<SummaryTicketDto> t_Tickets;

        if (!string.IsNullOrWhiteSpace(Search))
        {
            t_Tickets = (await m_TicketService.SearchAsync(Search!)).ToList();
        }
        else
        {
            t_Tickets = (await m_TicketService.GetAllAsync()).ToList();
        }

        if (!string.IsNullOrWhiteSpace(Status))
        {
            t_Tickets = t_Tickets.Where(T => string.Equals(T.Status, Status, StringComparison.Ordinal)).ToList();
        }

        return Ok(t_Tickets);
    }

    /// <summary>
    /// GET /api/tickets/{id} — Retrieve full details of a specific ticket by ID.
    /// </summary>
    /// <param name="Id">Unique identifier of the ticket to retrieve.</param>
    /// <returns>Full TicketDetailDto with all steps, dependencies, and audit timestamps.</returns>
    /// <response code="200">Returns the full ticket detail.</response>
    /// <response code="404">Ticket not found.</response>
    [HttpGet("{id}")]
    public async Task<ActionResult<TicketDetailDto>> GetTicketById(int Id)
    {
        var t_Ticket = await m_TicketService.GetByIdAsync(Id);

        if (t_Ticket == null)
        {
            return NotFound(
                new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                    Title = "Not Found",
                    Detail = $"Ticket with ID {Id} not found"
                });
        }

        var t_Dto = _MapToDetailDto(t_Ticket);
        return Ok(t_Dto);
    }

    /// <summary>
    /// POST /api/tickets — Create a new ticket with specified details.
    /// </summary>
    /// <param name="Dto">Ticket creation data including name, description, steps, and dependencies.</param>
    /// <returns>The created TicketDetailDto with assigned ID and audit timestamps.</returns>
    /// <response code="201">Returns the newly created ticket with full details.</response>
    /// <response code="400">Invalid input data or business rule violation (e.g., invalid dependencies, circular dependency).</response>
    [HttpPost]
    public async Task<ActionResult<TicketDetailDto>> CreateTicket([FromBody] CreateTicketRequestDto Dto)
    {
        if (!ModelState.IsValid)
        {
            var t_Errors = ModelState
                .Where(M => M.Value!.Errors.Any())
                .GroupBy(M => M.Key, M => M.Value!.Errors.Select(E => E.ErrorMessage), StringComparer.Ordinal)
                .ToDictionary(G => G.Key, G => G.ToList(), StringComparer.Ordinal);

            return BadRequest(
                new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Title = "Bad Request",
                    Detail = "One or more validation errors occurred.",
                    Extensions =
                    {
                        ["errors"] = t_Errors
                    }
                });
        }

        try
        {
            var t_Ticket = await m_TicketService.CreateTicketAsync(Dto);

            return CreatedAtAction(
                nameof(GetTicketById),
                new { id = t_Ticket.Id },
                t_Ticket);
        }
        catch (Exception t_Exception)
        {
            return BadRequest(
                new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Title = "Bad Request",
                    Detail = t_Exception.Message
                });
        }
    }

    /// <summary>
    /// PUT /api/tickets/{id} — Partial update of an existing ticket. Only provided fields are modified; omitted fields retain their existing values.
    /// </summary>
    /// <param name="Id">The ID of the ticket to update.</param>
    /// <param name="Dto">Partial update data with only the fields to be changed.</param>
    /// <returns>The updated TicketDetailDto with refreshed audit timestamps.</returns>
    /// <response code="200">Returns the updated ticket with full details.</response>
    /// <response code="400">Invalid input data or business rule violation (e.g., invalid dependencies, circular dependency).</response>
    /// <response code="404">Ticket not found.</response>
    [HttpPut("{id}")]
    public async Task<ActionResult<TicketDetailDto>> UpdateTicket(int Id, [FromBody] UpdateTicketRequestDto Dto)
    {
        var t_Existing = await m_TicketService.GetByIdAsync(Id);

        if (t_Existing == null)
        {
            return NotFound(
                new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                    Title = "Not Found",
                    Detail = $"Ticket with ID {Id} not found."
                });
        }

        try
        {
            var t_Ticket = await m_TicketService.UpdateTicketAsync(Id, Dto);

            return Ok(t_Ticket);
        }
        catch (Exception t_Exception)
        {
            return BadRequest(
                new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Title = "Bad Request",
                    Detail = t_Exception.Message
                });
        }
    }

    /// <summary>
    /// DELETE /api/tickets/{id} — Delete an existing ticket by ID. Cascade deletes associated steps and dependency records.
    /// </summary>
    /// <param name="Id">The ID of the ticket to delete.</param>
    /// <returns>204 No Content on success; 404 if ticket not found; 400 if other tickets depend on this one.</returns>
    /// <response code="204">Ticket and associated data deleted successfully.</response>
    /// <response code="400">Cannot delete — other tickets depend on this ticket.</response>
    /// <response code="404">Ticket not found.</response>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTicket(int Id)
    {
        var t_Existing = await m_TicketService.GetByIdAsync(Id);

        if (t_Existing == null)
        {
            return NotFound(
                new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                    Title = "Not Found",
                    Detail = $"Ticket with ID {Id} not found."
                });
        }

        try
        {
            await m_TicketService.DeleteTicketAsync(Id);

            return NoContent();
        }
        catch (Exception t_Exception)
        {
            return BadRequest(
                new Microsoft.AspNetCore.Mvc.ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Title = "Bad Request",
                    Detail = t_Exception.Message
                });
        }
    }

    static TicketDetailDto _MapToDetailDto(Ticket Ticket)
    {
        return new TicketDetailDto
        {
            Id = Ticket.Id,
            Status = Ticket.Status,
            Name = Ticket.Name,
            Description = Ticket.Description,
            ImplementationSteps = Ticket.Steps.Where(S => S is ImplementationStep).Select(Step => new StepDetailDto
            {
                Id = Step.Id,
                Content = Step.Content,
                RequiredSkills = Step.RequiredSkills
            }).ToList(),
            ValidationSteps = Ticket.Steps.Where(S => S is ValidationStep).Select(Step => new StepDetailDto
            {
                Id = Step.Id,
                Content = Step.Content,
                RequiredSkills = Step.RequiredSkills
            }).ToList(),
            DependsOnIds = Ticket.Dependencies?.Select(D => D.TargetTicketId).ToList() ?? new List<int>(),
            CreatedAt = Ticket.CreatedAt,
            UpdatedAt = Ticket.UpdatedAt
        };
    }
}
