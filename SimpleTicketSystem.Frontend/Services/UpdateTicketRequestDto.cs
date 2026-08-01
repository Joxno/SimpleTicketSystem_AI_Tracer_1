namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Partial-update request DTO for modifying an existing ticket. All fields are optional — only provided fields are modified.
/// </summary>
public sealed record UpdateTicketRequestDto
{
    public string? Name { get; init; }
    public string? Description { get; init; }
    public string? Status { get; init; }
    public List<StepInputDto>? ImplementationSteps { get; init; }
    public List<StepInputDto>? ValidationSteps { get; init; }
    public List<int>? DependsOnIds { get; init; }
}
