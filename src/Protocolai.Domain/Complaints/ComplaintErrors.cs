using Protocolai.Domain.Common;

namespace Protocolai.Domain.Complaints;

public static class ComplaintErrors
{
    public static readonly Error NotFound =
        new("COMPLAINT_NOT_FOUND", "Reclamação não encontrada.", ErrorType.NotFound);

    public static readonly Error Resolved =
        new("COMPLAINT_RESOLVED", "Reclamação resolvida não pode ser alterada. Reabra para continuar.", ErrorType.Conflict);

    public static readonly Error NotResolved =
        new("COMPLAINT_NOT_RESOLVED", "Somente uma reclamação resolvida pode ser reaberta.", ErrorType.Conflict);

    public static readonly Error ContactNotFound =
        new("CONTACT_NOT_FOUND", "Contato não encontrado.", ErrorType.NotFound);

    public static readonly Error EvidenceNotFound =
        new("EVIDENCE_NOT_FOUND", "Prova não encontrada.", ErrorType.NotFound);

    public static readonly Error HistoryNotRequested =
        new("HISTORY_NOT_REQUESTED", "Registre o pedido de histórico antes do recebimento.", ErrorType.Conflict);

    public static readonly Error ChargeNotDisputed =
        new("CHARGE_NOT_DISPUTED", "A reclamação não trata de cobrança indevida ou serviço não solicitado.", ErrorType.Conflict);

    public static readonly Error EvidenceLimitReached =
        new("EVIDENCE_LIMIT_REACHED", $"Cada reclamação aceita até {Complaint.MaxEvidences} provas.", ErrorType.Conflict);

    public static readonly Error IdAlreadyInUse =
        new("ID_ALREADY_IN_USE", "O identificador informado já está em uso. Gere outro.", ErrorType.Conflict, "id");

    public static Error FutureDate(string field) =>
        new("DATE_IN_FUTURE", "A data não pode estar no futuro.", ErrorType.Validation, field);

    public static Error DateBefore(string field, string reference) =>
        new("DATE_OUT_OF_ORDER", $"A data não pode ser anterior a {reference}.", ErrorType.Validation, field);
}