namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Full ticket detail DTO including steps, dependencies, and audit timestamps.
/// </summary>
public sealed record TicketDetailDto(
    int Id,
    string Status,
    string Name,
    string? Description,
    List<StepDetailDto> ImplementationSteps,
    List<StepDetailDto> ValidationSteps,
    List<int> DependsOnIds,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

