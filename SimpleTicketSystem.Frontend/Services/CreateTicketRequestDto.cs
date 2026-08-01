namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Request DTO for creating a new ticket. Name is required; all other fields are optional.
/// </summary>
public sealed record CreateTicketRequestDto(
    string Name,
    string? Description,
    string? Status,
    List<StepInputDto>? ImplementationSteps,
    List<StepInputDto>? ValidationSteps,
    List<int>? DependsOnIds);

