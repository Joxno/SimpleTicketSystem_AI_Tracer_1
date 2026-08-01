namespace SimpleTicketSystem.Api.Dtos;

public record SummaryTicketDto
{
    public int Id { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<int> DependsOnIds { get; set; } = new();
}
