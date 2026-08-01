namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Step detail DTO for implementation and validation steps.
/// </summary>
public sealed record StepDetailDto(
    int Id,
    string Content,
    string? RequiredSkills);
