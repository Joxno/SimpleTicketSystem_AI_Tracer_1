namespace SimpleTicketSystem.Frontend.Services;

public class LoadingStateService
{
    private bool m_ListLoading;
    private bool m_SearchLoading;
    private bool m_CreateLoading;
    private bool m_UpdateLoading;
    private bool m_DeleteLoading;

    public bool ListLoading
    {
        get => m_ListLoading;
        set
        {
            m_ListLoading = value;
            _OnStateChanged();
        }
    }

    public bool SearchLoading
    {
        get => m_SearchLoading;
        set
        {
            m_SearchLoading = value;
            _OnStateChanged();
        }
    }

    public bool CreateLoading
    {
        get => m_CreateLoading;
        set
        {
            m_CreateLoading = value;
            _OnStateChanged();
        }
    }

    public bool UpdateLoading
    {
        get => m_UpdateLoading;
        set
        {
            m_UpdateLoading = value;
            _OnStateChanged();
        }
    }

    public bool DeleteLoading
    {
        get => m_DeleteLoading;
        set
        {
            m_DeleteLoading = value;
            _OnStateChanged();
        }
    }

    public event EventHandler? StateChanged;

    private void _OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}
