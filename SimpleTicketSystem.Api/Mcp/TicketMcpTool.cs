using System.ComponentModel;
using ModelContextProtocol.Server;
using SimpleTicketSystem.Api.Dtos;
using SimpleTicketSystem.Api.Models;
using SimpleTicketSystem.Api.Services;

namespace SimpleTicketSystem.Api.Mcp;

[McpServerToolType]
public class TicketMcpTool
{
    private readonly ITicketService m_TicketService;

    public TicketMcpTool(ITicketService TicketService) => m_TicketService = TicketService;

    [McpServerTool]
    [Description("Read full details of a specific ticket by ID")]
    public async Task<object?> ReadTicket(
        [Description("The ID of the ticket to read")] int TicketId)
    {
        var t_Ticket = await m_TicketService.GetByIdAsync(TicketId);

        if (t_Ticket == null)
            return new { error = true, message = $"Ticket with ID {TicketId} not found" };

        return t_Ticket.FromModel();
    }

    [McpServerTool]
    [Description("Create a new ticket with specified details")]
    public async Task<object?> CreateTicket(
        [Description("Short title/name of the ticket (required)")] string Name,
        [Description("Detailed description of the ticket (optional)")] string? Description = null,
        [Description("Initial status (optional, defaults to configured default)")] string? Status = null,
        [Description("Implementation steps as array of {content, requiredSkills} (optional)")] StepInputDto[]? ImplementationSteps = null,
        [Description("Validation steps as array of {content, requiredSkills} (optional)")] StepInputDto[]? ValidationSteps = null,
        [Description("Array of ticket IDs this ticket depends on (optional)")] List<int>? DependsOnIds = null)
    {
        var t_RequestDto = new CreateTicketRequestDto
        {
            Name = Name,
            Description = Description,
            Status = Status,
            ImplementationSteps = ImplementationSteps?.ToList(),
            ValidationSteps = ValidationSteps?.ToList(),
            DependsOnIds = DependsOnIds
        };

        try
        {
            var t_Result = await m_TicketService.CreateTicketAsync(t_RequestDto);
            return t_Result;
        }
        catch (Exception t_Ex)
        {
            return McpResponseHelper.CreateErrorResponse(t_Ex);
        }
    }

    [McpServerTool]
    [Description("Update an existing ticket's properties (partial update)")]
    public async Task<object?> UpdateTicket(
        [Description("The ID of the ticket to update")] int TicketId,
        [Description("New name for the ticket (optional)")] string? Name = null,
        [Description("New description (optional)")] string? Description = null,
        [Description("New status (optional)")] string? Status = null,
        [Description("Implementation steps to replace (optional)")] StepInputDto[]? ImplementationSteps = null,
        [Description("Validation steps to replace (optional)")] StepInputDto[]? ValidationSteps = null,
        [Description("Dependencies to set (optional, replaces existing)")] List<int>? DependsOnIds = null)
    {
        var t_RequestDto = new UpdateTicketRequestDto
        {
            Name = Name,
            Description = Description,
            Status = Status,
            ImplementationSteps = ImplementationSteps?.ToList(),
            ValidationSteps = ValidationSteps?.ToList(),
            DependsOnIds = DependsOnIds
        };

        try
        {
            var t_Ticket = await m_TicketService.UpdateTicketAsync(TicketId, t_RequestDto);

            if (t_Ticket == null)
                return new { error = true, message = $"Ticket with ID {TicketId} not found" };

            return t_Ticket;
        }
        catch (Exception t_Ex)
        {
            return McpResponseHelper.CreateErrorResponse(t_Ex);
        }
    }

    [McpServerTool]
    [Description("Delete a ticket by ID")]
    public async Task<object?> DeleteTicket(
        [Description("The ID of the ticket to delete")] int TicketId)
    {
        try
        {
            var t_Result = await m_TicketService.DeleteTicketAsync(TicketId);

            if (!t_Result)
                return new { error = true, message = $"Failed to delete ticket with ID {TicketId}" };

            return new { success = true, message = $"Ticket {TicketId} deleted successfully" };
        }
        catch (Exception t_Ex)
        {
            return McpResponseHelper.CreateErrorResponse(t_Ex);
        }
    }

    [McpServerTool]
    [Description("Change the status of an existing ticket")]
    public async Task<object?> ChangeStatus(
        [Description("The ID of the ticket to update")] int TicketId,
        [Description("New status value (must be a valid configured status)")] string NewStatus)
    {
        try
        {
            var t_Result = await m_TicketService.ChangeStatusAsync(TicketId, NewStatus);
            return t_Result;
        }
        catch (Exception t_Ex)
        {
            return McpResponseHelper.CreateErrorResponse(t_Ex);
        }
    }

    [McpServerTool]
    [Description("Search for tickets by keyword across name and description")]
    public async Task<object?> SearchForTicket(
        [Description("Search keyword to match against ticket names and descriptions")] string Query)
    {
        try
        {
            var t_Results = await m_TicketService.SearchAsync(Query);

            return t_Results.Select(Result => new
            {
                Result.Id,
                Result.Status,
                Result.Name,
                Result.Description,
                Result.DependsOnIds
            }).ToArray();
        }
        catch (Exception t_Ex)
        {
            return McpResponseHelper.CreateErrorResponse(t_Ex);
        }
    }
}
