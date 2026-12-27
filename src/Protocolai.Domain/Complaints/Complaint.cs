using Protocolai.Domain.Common;

namespace Protocolai.Domain.Complaints;

public sealed record ComplaintDetails(
    string CompanyName,
    CompanySector Sector,
    ComplaintCategory Category,
    string Subject,
    string Description,
    DateTimeOffset RegisteredAt);

/// <summary>Reclamação de um consumidor contra uma empresa, com seus contatos e provas.</summary>
/// <example><c>var complaint = Complaint.Open(id, ownerId, details, now).Value;</c></example>
public sealed class Complaint
{
    public const int MaxEvidences = 20;

    private readonly List<Contact> _contacts = [];
    private readonly List<Evidence> _evidences = [];

    private Complaint()
    {
    }

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public string CompanyName { get; private set; } = string.Empty;

    public CompanySector Sector { get; private set; }

    public ComplaintCategory Category { get; private set; }

    public string Subject { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public ComplaintStatus Status { get; private set; }

    /// <summary>Quando a demanda foi registrada na empresa. É o início do prazo de resposta.</summary>
    public DateTimeOffset RegisteredAt { get; private set; }

    public DateTimeOffset? AnsweredAt { get; private set; }

    public string? AnswerSummary { get; private set; }

    public DateTimeOffset? ChargeSuspendedAt { get; private set; }

    public DateTimeOffset? HistoryRequestedAt { get; private set; }

    public DateTimeOffset? HistoryReceivedAt { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyCollection<Contact> Contacts => _contacts;

    public IReadOnlyCollection<Evidence> Evidences => _evidences;

    public bool DisputesCharge => Category is ComplaintCategory.UndueCharge or ComplaintCategory.UnsolicitedService;

    public static Result<Complaint> Open(Guid id, Guid ownerId, ComplaintDetails details, DateTimeOffset now)
    {
        if (details.RegisteredAt > now)
        {
            return ComplaintErrors.FutureDate("registeredAt");
        }

        var complaint = new Complaint { Id = id, OwnerId = ownerId, Status = ComplaintStatus.Open };
        complaint.Apply(details, now);
        return complaint;
    }

    public Result Update(ComplaintDetails details, DateTimeOffset now)
    {
        if (CheckChange("registeredAt", details.RegisteredAt, now) is { } error)
        {
            return error;
        }

        if (EarliestOutcome() is { } earliest && details.RegisteredAt > earliest)
        {
            return new Error(
                "DATE_OUT_OF_ORDER",
                "O registro não pode ser posterior à resposta ou à suspensão da cobrança já informadas.",
                ErrorType.Validation,
                "registeredAt");
        }

        Apply(details, now);
        return Result.Success();
    }

    public Result RegisterAnswer(DateTimeOffset answeredAt, string summary, DateTimeOffset now)
    {
        if (CheckChange("answeredAt", answeredAt, now, RegisteredAt, "o registro") is { } error)
        {
            return error;
        }

        AnsweredAt = answeredAt;
        AnswerSummary = summary;
        Status = ComplaintStatus.Answered;
        UpdatedAt = now;
        return Result.Success();
    }

    public Result RegisterChargeSuspension(DateTimeOffset suspendedAt, DateTimeOffset now)
    {
        if (!DisputesCharge)
        {
            return ComplaintErrors.ChargeNotDisputed;
        }

        if (CheckChange("occurredAt", suspendedAt, now, RegisteredAt, "o registro") is { } error)
        {
            return error;
        }

        ChargeSuspendedAt = suspendedAt;
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>Registra um pedido de histórico. Um novo pedido reinicia o prazo e limpa o recebimento anterior.</summary>
    public Result RequestHistory(DateTimeOffset requestedAt, DateTimeOffset now)
    {
        if (CheckChange("occurredAt", requestedAt, now) is { } error)
        {
            return error;
        }

        HistoryRequestedAt = requestedAt;
        HistoryReceivedAt = null;
        UpdatedAt = now;
        return Result.Success();
    }

    public Result ReceiveHistory(DateTimeOffset receivedAt, DateTimeOffset now)
    {
        if (HistoryRequestedAt is not { } requestedAt)
        {
            return ComplaintErrors.HistoryNotRequested;
        }

        if (CheckChange("occurredAt", receivedAt, now, requestedAt, "o pedido de histórico") is { } error)
        {
            return error;
        }

        HistoryReceivedAt = receivedAt;
        UpdatedAt = now;
        return Result.Success();
    }

    public Result Resolve(DateTimeOffset now)
    {
        if (Status == ComplaintStatus.Resolved)
        {
            return ComplaintErrors.Resolved;
        }

        Status = ComplaintStatus.Resolved;
        ResolvedAt = now;
        UpdatedAt = now;
        return Result.Success();
    }

    public Result Reopen(DateTimeOffset now)
    {
        if (Status != ComplaintStatus.Resolved)
        {
            return ComplaintErrors.NotResolved;
        }

        Status = AnsweredAt is null ? ComplaintStatus.Open : ComplaintStatus.Answered;
        ResolvedAt = null;
        UpdatedAt = now;
        return Result.Success();
    }

    public Result<Contact> AddContact(Guid contactId, ContactDetails details, DateTimeOffset now)
    {
        if (CheckChange("occurredAt", details.OccurredAt, now) is { } error)
        {
            return error;
        }

        var contact = new Contact(contactId, details);
        _contacts.Add(contact);
        UpdatedAt = now;
        return contact;
    }

    public Result RemoveContact(Guid contactId, DateTimeOffset now)
    {
        if (Status == ComplaintStatus.Resolved)
        {
            return ComplaintErrors.Resolved;
        }

        if (_contacts.RemoveAll(contact => contact.Id == contactId) == 0)
        {
            return ComplaintErrors.ContactNotFound;
        }

        UpdatedAt = now;
        return Result.Success();
    }

    public Result RequestRecording(Guid contactId, DateTimeOffset requestedAt, DateTimeOffset now)
    {
        if (_contacts.Find(contact => contact.Id == contactId) is not { } contact)
        {
            return ComplaintErrors.ContactNotFound;
        }

        if (CheckChange("occurredAt", requestedAt, now, contact.OccurredAt, "o contato") is { } error)
        {
            return error;
        }

        contact.RequestRecording(requestedAt);
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>Verifica se a reclamação aceita mais uma prova, antes de gravar o arquivo.</summary>
    public Result CheckCanAddEvidence()
    {
        if (Status == ComplaintStatus.Resolved)
        {
            return ComplaintErrors.Resolved;
        }

        return _evidences.Count >= MaxEvidences ? ComplaintErrors.EvidenceLimitReached : Result.Success();
    }

    public Result<Evidence> AddEvidence(Guid evidenceId, StoredFile file, string? description, DateTimeOffset now)
    {
        if (CheckCanAddEvidence() is { IsFailure: true } refusal)
        {
            return refusal.Error;
        }

        var evidence = new Evidence(evidenceId, file, description, now);
        _evidences.Add(evidence);
        UpdatedAt = now;
        return evidence;
    }

    public Result RemoveEvidence(Guid evidenceId, DateTimeOffset now)
    {
        if (Status == ComplaintStatus.Resolved)
        {
            return ComplaintErrors.Resolved;
        }

        if (_evidences.RemoveAll(evidence => evidence.Id == evidenceId) == 0)
        {
            return ComplaintErrors.EvidenceNotFound;
        }

        UpdatedAt = now;
        return Result.Success();
    }

    private void Apply(ComplaintDetails details, DateTimeOffset now)
    {
        CompanyName = details.CompanyName;
        Sector = details.Sector;
        Category = details.Category;
        Subject = details.Subject;
        Description = details.Description;
        RegisteredAt = details.RegisteredAt;
        UpdatedAt = now;
    }

    private DateTimeOffset? EarliestOutcome() =>
        new[] { AnsweredAt, ChargeSuspendedAt }.Where(date => date is not null).Min();

    private Error? CheckChange(
        string field, DateTimeOffset date, DateTimeOffset now, DateTimeOffset? notBefore = null, string? reference = null)
    {
        if (Status == ComplaintStatus.Resolved)
        {
            return ComplaintErrors.Resolved;
        }

        if (date > now)
        {
            return ComplaintErrors.FutureDate(field);
        }

        return date < notBefore ? ComplaintErrors.DateBefore(field, reference!) : null;
    }
}