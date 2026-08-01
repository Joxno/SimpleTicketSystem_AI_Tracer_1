using SimpleTicketSystem.Api.Models;

namespace SimpleTicketSystem.Api.Dtos;

public static class StepDetailDtoMapper
{
    public static StepDetailDto FromModel(this Step Model) => new()
    {
        Id = Model.Id,
        Content = Model.Content,
        RequiredSkills = Model.RequiredSkills
    };
}
