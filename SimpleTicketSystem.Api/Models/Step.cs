using System.ComponentModel.DataAnnotations;

namespace SimpleTicketSystem.Api.Models;

public abstract class Step
{
    public int Id { get; set; }
    public int TicketId { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Content { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? RequiredSkills { get; set; }

    public string? StepType { get; set; }
}
