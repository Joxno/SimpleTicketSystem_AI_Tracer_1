using System.ComponentModel.DataAnnotations;

namespace SimpleTicketSystem.Api.Dtos;

public record CreateTicketRequestDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Status { get; set; }

    public List<StepInputDto>? ImplementationSteps { get; set; }

    public List<StepInputDto>? ValidationSteps { get; set; }

    public List<int>? DependsOnIds { get; set; }
}
