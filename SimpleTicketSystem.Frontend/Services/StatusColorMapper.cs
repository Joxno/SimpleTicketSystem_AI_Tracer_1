using MudBlazor;

namespace SimpleTicketSystem.Frontend.Services;

public static class StatusColorMapper
{
    private static readonly Dictionary<string, Color> m_StatusColors = new(StringComparer.OrdinalIgnoreCase)
    {
        { "Draft", Color.Default },
        { "Ready", Color.Info },
        { "InProgress", Color.Warning },
        { "Completed", Color.Success }
    };

    public static Color GetColorForStatus(string Status)
    {
        var t_Color = m_StatusColors.TryGetValue(Status, out var t_FoundColor) ? t_FoundColor : Color.Default;
        return t_Color;
    }
}
