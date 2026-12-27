using Protocolai.Domain.Complaints;
using Protocolai.Domain.LegalDeadlines;

namespace Protocolai.Application.Dossiers;

internal static class DossierLabels
{
    public static string Of(ComplaintCategory category) => category switch
    {
        ComplaintCategory.General => "Reclamação geral",
        ComplaintCategory.UndueCharge => "Cobrança indevida",
        ComplaintCategory.UnsolicitedService => "Serviço não solicitado",
        ComplaintCategory.Cancellation => "Cancelamento",
        _ => throw Unknown(category),
    };

    public static string Of(ComplaintStatus status) => status switch
    {
        ComplaintStatus.Open => "Sem resposta da empresa",
        ComplaintStatus.Answered => "Respondida pela empresa",
        ComplaintStatus.Resolved => "Resolvida",
        _ => throw Unknown(status),
    };

    public static string Of(ContactChannel channel) => channel switch
    {
        ContactChannel.Phone => "telefone",
        ContactChannel.Chat => "chat",
        ContactChannel.Messaging => "aplicativo de mensagens",
        ContactChannel.Email => "e-mail",
        ContactChannel.InPerson => "atendimento presencial",
        _ => throw Unknown(channel),
    };

    public static string Of(DeadlineKind kind) => kind switch
    {
        DeadlineKind.ProviderResponse => "Resposta da empresa",
        DeadlineKind.ChargeSuspension => "Suspensão da cobrança ou do serviço",
        DeadlineKind.HistoryDelivery => "Envio do histórico",
        DeadlineKind.RecordingRetention => "Guarda mínima da gravação",
        _ => throw Unknown(kind),
    };

    /// <summary>Na guarda de gravação, "cumprido" significa que o consumidor pediu a gravação a tempo.</summary>
    public static string Of(LegalDeadline deadline) => (deadline.Kind, deadline.Status) switch
    {
        (_, DeadlineStatus.OnTrack or DeadlineStatus.DueSoon) => "Em andamento",
        (DeadlineKind.RecordingRetention, DeadlineStatus.Overdue) => "Encerrado",
        (DeadlineKind.RecordingRetention, DeadlineStatus.Fulfilled) => "Gravação pedida no prazo",
        (DeadlineKind.RecordingRetention, DeadlineStatus.FulfilledLate) => "Gravação pedida após o prazo",
        (_, DeadlineStatus.Overdue) => "Vencido",
        (_, DeadlineStatus.Fulfilled) => "Cumprido",
        (_, DeadlineStatus.FulfilledLate) => "Cumprido com atraso",
        _ => throw Unknown(deadline.Status),
    };

    private static ArgumentOutOfRangeException Unknown(Enum value) =>
        new(nameof(value), value, "Valor sem rótulo no dossiê.");
}