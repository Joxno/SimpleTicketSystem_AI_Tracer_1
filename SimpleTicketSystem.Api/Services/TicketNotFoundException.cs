using System.Runtime.Serialization;

namespace SimpleTicketSystem.Api.Services;

[Serializable]
public class TicketNotFoundException : Exception
{
    public int TicketId { get; }

    public TicketNotFoundException(int TicketId)
        : base($"Ticket with ID {TicketId} was not found.")
    {
        this.TicketId = TicketId;
    }

#pragma warning disable CS8618
    public TicketNotFoundException()
        : base("Ticket not found.")
    {
    }

    public TicketNotFoundException(string Message)
        : base(Message)
    {
    }

    public TicketNotFoundException(string Message, Exception InnerException)
        : base(Message, InnerException)
    {
    }
#pragma warning restore CS8618

#pragma warning disable SYSLIB0051, CS8618
    protected TicketNotFoundException(SerializationInfo Info, StreamingContext Context)
        : base(Info, Context)
    {
    }
#pragma warning restore SYSLIB0051, CS8618
}
