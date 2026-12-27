namespace Protocolai.Domain.LegalDeadlines;

public enum DeadlineKind
{
    ProviderResponse,
    ChargeSuspension,
    HistoryDelivery,
    RecordingRetention,
}

public enum DeadlineStatus
{
    OnTrack,
    DueSoon,
    Overdue,
    Fulfilled,
    FulfilledLate,
}

/// <summary>Prazo legal calculado para um fato da reclamação. Nunca é persistido.</summary>
/// <param name="ContactId">Contato que originou o prazo; presente apenas na guarda de gravação.</param>
public sealed record LegalDeadline(
    DeadlineKind Kind,
    string LegalBasis,
    DateTimeOffset StartsAt,
    DateTimeOffset DueAt,
    DeadlineStatus Status,
    Guid? ContactId = null)
{
    public bool IsPending => Status is DeadlineStatus.OnTrack or DeadlineStatus.DueSoon or DeadlineStatus.Overdue;
}