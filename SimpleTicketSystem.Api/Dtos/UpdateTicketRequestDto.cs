namespace SimpleTicketSystem.Api.Dtos;

public record UpdateTicketRequestDto
{
    public string? Name { get; set; }

    public string? Description { get; set; }

    public string? Status { get; set; }

    public List<StepInputDto>? ImplementationSteps { get; set; }

    public List<StepInputDto>? ValidationSteps { get; set; }

    public List<int>? DependsOnIds { get; set; }
}
