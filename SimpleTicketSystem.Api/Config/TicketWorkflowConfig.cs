namespace SimpleTicketSystem.Api.Config;

public class TicketWorkflowConfig
{
    public string? DefaultStatus { get; set; }
    public List<string>? ValidStatuses { get; set; }
    public List<TransitionRule>? Transitions { get; set; }
}
