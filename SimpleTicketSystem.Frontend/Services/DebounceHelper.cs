namespace SimpleTicketSystem.Frontend.Services;

public sealed class DebounceHelper : IDisposable
{
    private readonly int m_DelayMilliseconds;
    private Timer? m_Timer;
    private bool m_Disposed;

    public DebounceHelper(int DelayMilliseconds = 300)
    {
        m_DelayMilliseconds = DelayMilliseconds;
    }

    public void Invoke(Action Action)
    {
        m_Timer?.Dispose();
        m_Timer = new Timer(_ => Action(), null, m_DelayMilliseconds, Timeout.Infinite);
    }

    public void Dispose()
    {
        if (!m_Disposed)
        {
            m_Timer?.Dispose();
            m_Disposed = true;
        }
    }
}
