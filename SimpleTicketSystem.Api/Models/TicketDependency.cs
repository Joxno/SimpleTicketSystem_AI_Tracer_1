using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SimpleTicketSystem.Api.Models;

public class TicketDependency
{
    [Key]
    [ForeignKey("SourceTicket")]
    public int SourceTicketId { get; set; }

    [Key]
    [ForeignKey("TargetTicket")]
    public int TargetTicketId { get; set; }

    public Ticket SourceTicket { get; set; } = null!;

    public Ticket TargetTicket { get; set; } = null!;
}
