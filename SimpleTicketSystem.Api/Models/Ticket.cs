namespace SimpleTicketSystem.Api.Models;

public class Ticket
{
    public int Id { get; set; }
    public string Status { get; set; } = "Draft";
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<Step> Steps { get; set; } = new();
    public List<TicketDependency> Dependencies { get; set; } = new();
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
