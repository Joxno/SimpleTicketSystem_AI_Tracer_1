using System.Runtime.Serialization;

namespace SimpleTicketSystem.Api.Services;

[Serializable]
public class CircularDependencyException : Exception
{
    public int[] TicketIds { get; }

    public CircularDependencyException(int[] TicketIds)
        : base($"Circular dependency detected among tickets: {string.Join(", ", TicketIds)}")
    {
        this.TicketIds = TicketIds;
    }

#pragma warning disable CS8618
    public CircularDependencyException()
        : base("Circular dependency detected.")
    {
    }

    public CircularDependencyException(string Message)
        : base(Message)
    {
    }

    public CircularDependencyException(string Message, Exception InnerException)
        : base(Message, InnerException)
    {
    }
#pragma warning restore CS8618

#pragma warning disable SYSLIB0051, CS8618
    protected CircularDependencyException(SerializationInfo Info, StreamingContext Context)
        : base(Info, Context)
    {
    }
#pragma warning restore SYSLIB0051, CS8618
}
