using System.Runtime.Serialization;

namespace SimpleTicketSystem.Api.Services;

[Serializable]
public class InvalidStatusTransitionException : Exception
{
    public string FromStatus { get; }
    public string ToStatus { get; }

    public InvalidStatusTransitionException(string FromStatus, string ToStatus)
        : base($"Cannot transition ticket from '{FromStatus}' to '{ToStatus}'. This transition is not allowed.")
    {
        this.FromStatus = FromStatus;
        this.ToStatus = ToStatus;
    }

#pragma warning disable CS8618
    public InvalidStatusTransitionException()
        : base("Invalid status transition.")
    {
    }

    public InvalidStatusTransitionException(string Message)
        : base(Message)
    {
    }

    public InvalidStatusTransitionException(string Message, Exception InnerException)
        : base(Message, InnerException)
    {
    }
#pragma warning restore CS8618

#pragma warning disable SYSLIB0051, CS8618
    protected InvalidStatusTransitionException(SerializationInfo Info, StreamingContext Context)
        : base(Info, Context)
    {
    }
#pragma warning restore SYSLIB0051, CS8618
}
