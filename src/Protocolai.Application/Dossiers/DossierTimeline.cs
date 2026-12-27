using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Dossiers;

internal static class DossierTimeline
{
    /// <summary>Reúne os fatos da reclamação em ordem crescente.</summary>
    public static IReadOnlyList<DossierEvent> Of(Complaint complaint)
    {
        var events = new List<DossierEvent> { new(complaint.RegisteredAt, "Demanda registrada na empresa", []) };
        events.AddRange(complaint.Contacts.Select(ContactMade));
        events.AddRange(complaint.Contacts
            .Where(contact => contact.RecordingRequestedAt is not null)
            .Select(contact => new DossierEvent(
                contact.RecordingRequestedAt!.Value, "Gravação do atendimento solicitada", Detail("Protocolo", contact.ProtocolNumber))));

        AddIfHappened(events, complaint.ChargeSuspendedAt, "Cobrança ou serviço suspenso");
        AddIfHappened(events, complaint.HistoryRequestedAt, "Histórico solicitado");
        AddIfHappened(events, complaint.HistoryReceivedAt, "Histórico recebido");
        AddIfHappened(events, complaint.AnsweredAt, "Resposta da empresa", complaint.AnswerSummary);
        AddIfHappened(events, complaint.ResolvedAt, "Reclamação marcada como resolvida pelo consumidor");
        return [.. events.OrderBy(happened => happened.At)];
    }

    private static DossierEvent ContactMade(Contact contact) => new(
        contact.OccurredAt,
        $"Contato por {DossierLabels.Of(contact.Channel)}",
        [
            .. Detail("Protocolo", contact.ProtocolNumber),
            .. Detail("Atendente", contact.AttendantName),
            .. Detail("Anotações", contact.Notes),
        ]);

    private static string[] Detail(string label, string? value) => value is null ? [] : [$"{label}: {value}"];

    private static void AddIfHappened(List<DossierEvent> events, DateTimeOffset? at, string title, string? detail = null)
    {
        if (at is { } instant)
        {
            events.Add(new DossierEvent(instant, title, detail is null ? [] : [detail]));
        }
    }
}