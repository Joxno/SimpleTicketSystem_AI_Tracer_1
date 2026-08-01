using SimpleTicketSystem.Api.Models;

namespace SimpleTicketSystem.Api.Dtos;

public static class TicketDetailDtoMapper
{
    public static TicketDetailDto FromModel(this Ticket Model) => new()
    {
        Id = Model.Id,
        Status = Model.Status,
        Name = Model.Name,
        Description = Model.Description,
        ImplementationSteps = Model.Steps.Where(Step => Step is ImplementationStep).Select(Step => StepDetailDtoMapper.FromModel(Step)).ToList(),
        ValidationSteps = Model.Steps.Where(Step => Step is ValidationStep).Select(Step => StepDetailDtoMapper.FromModel(Step)).ToList(),
        DependsOnIds = Model.Dependencies?.Select(Dependency => Dependency.TargetTicketId).ToList() ?? new List<int>(),
        CreatedAt = Model.CreatedAt,
        UpdatedAt = Model.UpdatedAt
    };
}
