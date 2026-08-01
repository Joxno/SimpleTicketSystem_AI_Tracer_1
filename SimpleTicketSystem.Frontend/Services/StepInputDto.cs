namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Lightweight step input for creating or updating steps.
/// </summary>
public sealed record StepInputDto(
    string Content,
    string? RequiredSkills);
