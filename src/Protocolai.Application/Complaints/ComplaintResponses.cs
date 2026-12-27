using Protocolai.Domain.Complaints;
using Protocolai.Domain.LegalDeadlines;

namespace Protocolai.Application.Complaints;

public sealed record DeadlineResponse(
    DeadlineKind Kind, string LegalBasis, DateTimeOffset StartsAt, DateTimeOffset DueAt, DeadlineStatus Status, Guid? ContactId)
{
    internal static DeadlineResponse From(LegalDeadline deadline) => new(
        deadline.Kind, deadline.LegalBasis, deadline.StartsAt, deadline.DueAt, deadline.Status, deadline.ContactId);
}

public sealed record ContactResponse(
    Guid Id,
    ContactChannel Channel,
    DateTimeOffset OccurredAt,
    string? ProtocolNumber,
    string? AttendantName,
    string? Notes,
    DateTimeOffset? RecordingRequestedAt)
{
    internal static ContactResponse From(Contact contact) => new(
        contact.Id,
        contact.Channel,
        contact.OccurredAt,
        contact.ProtocolNumber,
        contact.AttendantName,
        contact.Notes,
        contact.RecordingRequestedAt);
}

public sealed record EvidenceResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeInBytes,
    string Sha256,
    string? Description,
    DateTimeOffset UploadedAt)
{
    internal static EvidenceResponse From(Evidence evidence) => new(
        evidence.Id,
        evidence.FileName,
        evidence.ContentType,
        evidence.SizeInBytes,
        evidence.Sha256,
        evidence.Description,
        evidence.UploadedAt);
}

/// <param name="NextDeadline">Primeiro prazo pendente que ainda não venceu.</param>
public sealed record ComplaintSummaryResponse(
    Guid Id,
    string CompanyName,
    string Subject,
    CompanySector Sector,
    ComplaintCategory Category,
    ComplaintStatus Status,
    DateTimeOffset RegisteredAt,
    DateTimeOffset UpdatedAt,
    DeadlineResponse? NextDeadline)
{
    internal static ComplaintSummaryResponse From(Complaint complaint, DateTimeOffset now)
    {
        var next = LegalDeadlineCalculator.Calculate(complaint, now)
            .FirstOrDefault(deadline => deadline.Status is DeadlineStatus.OnTrack or DeadlineStatus.DueSoon);
        return new ComplaintSummaryResponse(
            complaint.Id,
            complaint.CompanyName,
            complaint.Subject,
            complaint.Sector,
            complaint.Category,
            complaint.Status,
            complaint.RegisteredAt,
            complaint.UpdatedAt,
            next is null || complaint.Status == ComplaintStatus.Resolved ? null : DeadlineResponse.From(next));
    }
}

/// <param name="IsCoveredByDecree">Falso quando o decreto do SAC não se aplica ao setor ou à data; nesse caso não há prazos.</param>
public sealed record ComplaintResponse(
    Guid Id,
    string CompanyName,
    CompanySector Sector,
    ComplaintCategory Category,
    string Subject,
    string Description,
    ComplaintStatus Status,
    DateTimeOffset RegisteredAt,
    DateTimeOffset? AnsweredAt,
    string? AnswerSummary,
    DateTimeOffset? ChargeSuspendedAt,
    DateTimeOffset? HistoryRequestedAt,
    DateTimeOffset? HistoryReceivedAt,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset UpdatedAt,
    bool IsCoveredByDecree,
    IReadOnlyList<DeadlineResponse> Deadlines,
    IReadOnlyList<ContactResponse> Contacts,
    IReadOnlyList<EvidenceResponse> Evidences)
{
    internal static ComplaintResponse From(Complaint complaint, DateTimeOffset now) => new(
        complaint.Id,
        complaint.CompanyName,
        complaint.Sector,
        complaint.Category,
        complaint.Subject,
        complaint.Description,
        complaint.Status,
        complaint.RegisteredAt,
        complaint.AnsweredAt,
        complaint.AnswerSummary,
        complaint.ChargeSuspendedAt,
        complaint.HistoryRequestedAt,
        complaint.HistoryReceivedAt,
        complaint.ResolvedAt,
        complaint.UpdatedAt,
        LegalDeadlineCalculator.IsCoveredByDecree(complaint),
        [.. LegalDeadlineCalculator.Calculate(complaint, now).Select(DeadlineResponse.From)],
        [.. complaint.Contacts.OrderBy(contact => contact.OccurredAt).Select(ContactResponse.From)],
        [.. complaint.Evidences.OrderBy(evidence => evidence.UploadedAt).Select(EvidenceResponse.From)]);
}

public sealed record UpcomingDeadlineResponse(
    Guid ComplaintId, string CompanyName, string Subject, DeadlineResponse Deadline);

/// <summary>Resultado de uma criação que pode ser reenviada. <c>WasCreated</c> é falso quando o item já existia.</summary>
public sealed record Creation<T>(T Item, bool WasCreated);