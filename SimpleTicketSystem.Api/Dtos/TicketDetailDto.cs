namespace SimpleTicketSystem.Api.Dtos;

public record TicketDetailDto
{
    public int Id { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<StepDetailDto> ImplementationSteps { get; set; } = new();

    public List<StepDetailDto> ValidationSteps { get; set; } = new();

    public List<int> DependsOnIds { get; set; } = new();

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
