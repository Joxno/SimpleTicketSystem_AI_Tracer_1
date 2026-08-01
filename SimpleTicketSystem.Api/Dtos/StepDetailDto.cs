namespace SimpleTicketSystem.Api.Dtos;

public record StepDetailDto
{
    public int Id { get; set; }

    public string Content { get; set; } = string.Empty;

    public string? RequiredSkills { get; set; }
}
