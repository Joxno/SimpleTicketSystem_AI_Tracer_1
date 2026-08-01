using System.ComponentModel.DataAnnotations;

namespace SimpleTicketSystem.Api.Dtos;

public record StepRequestDto
{
    [Required]
    [MaxLength(1000)]
    public string Content { get; set; } = string.Empty;

    public string? RequiredSkills { get; set; }
}
