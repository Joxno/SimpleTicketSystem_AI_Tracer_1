using System.ComponentModel.DataAnnotations;

namespace SimpleTicketSystem.Api.Dtos;

public record StepInputDto
{
    [Required]
    public string Content { get; set; } = string.Empty;

    public List<string>? RequiredSkills { get; set; }
}
