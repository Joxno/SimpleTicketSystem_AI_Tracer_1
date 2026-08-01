namespace SimpleTicketSystem.Frontend.Services;

/// <summary>
/// Lightweight ticket summary for list/search results. Excludes step details.
/// </summary>
public sealed record SummaryTicketDto(
    int Id,
    string Status,
    string Name,
    string? Description,
    List<int> DependsOnIds);
