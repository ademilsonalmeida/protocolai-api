using Protocolai.Domain.Complaints;

namespace Protocolai.Domain.LegalDeadlines;

/// <summary>
/// Calcula os prazos de uma reclamação. O decreto é escolhido pela data de cada fato
/// (registro, pedido de histórico ou contato), não pela data da consulta.
/// </summary>
/// <example><c>LegalDeadlineCalculator.Calculate(complaint, timeProvider.GetUtcNow())</c></example>
public static class LegalDeadlineCalculator
{
    private static readonly Dictionary<DeadlineKind, TimeSpan> DueSoonWindows = new()
    {
        [DeadlineKind.ProviderResponse] = TimeSpan.FromDays(2),
        [DeadlineKind.ChargeSuspension] = TimeSpan.FromHours(12),
        [DeadlineKind.HistoryDelivery] = TimeSpan.FromDays(1),
        [DeadlineKind.RecordingRetention] = TimeSpan.FromDays(15),
    };

    public static IReadOnlyList<LegalDeadline> Calculate(Complaint complaint, DateTimeOffset now)
    {
        var deadlines = new List<LegalDeadline>();
        AddRegistrationDeadlines(complaint, now, deadlines);
        AddHistoryDeadline(complaint, now, deadlines);
        AddRecordingDeadlines(complaint, now, deadlines);
        return [.. deadlines.OrderBy(deadline => deadline.DueAt)];
    }

    public static bool IsCoveredByDecree(Complaint complaint) =>
        CoveringDecree(complaint, complaint.RegisteredAt) is not null;

    private static void AddRegistrationDeadlines(Complaint complaint, DateTimeOffset now, List<LegalDeadline> deadlines)
    {
        if (CoveringDecree(complaint, complaint.RegisteredAt) is not { } decree)
        {
            return;
        }

        var start = complaint.RegisteredAt;
        deadlines.Add(Build(DeadlineKind.ProviderResponse, start, decree.ResponseDue(start), complaint.AnsweredAt, now));

        if (complaint.DisputesCharge && decree.ChargeSuspensionDue(start) is { } suspension)
        {
            deadlines.Add(Build(DeadlineKind.ChargeSuspension, start, suspension, complaint.ChargeSuspendedAt, now));
        }
    }

    private static void AddHistoryDeadline(Complaint complaint, DateTimeOffset now, List<LegalDeadline> deadlines)
    {
        if (complaint.HistoryRequestedAt is { } requestedAt
            && CoveringDecree(complaint, requestedAt) is { } decree)
        {
            deadlines.Add(Build(
                DeadlineKind.HistoryDelivery, requestedAt, decree.HistoryDue(requestedAt), complaint.HistoryReceivedAt, now));
        }
    }

    private static void AddRecordingDeadlines(Complaint complaint, DateTimeOffset now, List<LegalDeadline> deadlines)
    {
        foreach (var contact in complaint.Contacts)
        {
            if (CoveringDecree(complaint, contact.OccurredAt) is { } decree
                && decree.RequiresRecordingOf(contact.Channel))
            {
                var start = contact.OccurredAt;
                var deadline = Build(
                    DeadlineKind.RecordingRetention, start, decree.RecordingDue(start), contact.RecordingRequestedAt, now);
                deadlines.Add(deadline with { ContactId = contact.Id });
            }
        }
    }

    private static SacDecree? CoveringDecree(Complaint complaint, DateTimeOffset factAt) =>
        SacDecree.InForceOn(BrazilianCalendar.DateOf(factAt)) is { } decree && decree.Covers(complaint.Sector)
            ? decree
            : null;

    private static LegalDeadline Build(
        DeadlineKind kind,
        DateTimeOffset startsAt,
        (DateTimeOffset DueAt, string LegalBasis) rule,
        DateTimeOffset? fulfilledAt,
        DateTimeOffset now) =>
        new(kind, rule.LegalBasis, startsAt, rule.DueAt, StatusOf(kind, rule.DueAt, fulfilledAt, now));

    private static DeadlineStatus StatusOf(
        DeadlineKind kind, DateTimeOffset dueAt, DateTimeOffset? fulfilledAt, DateTimeOffset now)
    {
        if (fulfilledAt is { } fulfilled)
        {
            return IsPast(dueAt, fulfilled) ? DeadlineStatus.FulfilledLate : DeadlineStatus.Fulfilled;
        }

        if (IsPast(dueAt, now))
        {
            return DeadlineStatus.Overdue;
        }

        return dueAt - now <= DueSoonWindows[kind] ? DeadlineStatus.DueSoon : DeadlineStatus.OnTrack;
    }

    private static bool IsPast(DateTimeOffset dueAt, DateTimeOffset instant) => instant > dueAt;
}