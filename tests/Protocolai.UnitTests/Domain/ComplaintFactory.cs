using Protocolai.Domain.Complaints;

namespace Protocolai.UnitTests.Domain;

internal static class ComplaintFactory
{
    public static DateTimeOffset SaoPaulo(int year, int month, int day, int hour = 10) =>
        new(year, month, day, hour, 0, 0, TimeSpan.FromHours(-3));

    public static ComplaintDetails Details(
        DateTimeOffset registeredAt,
        CompanySector sector = CompanySector.FederallyRegulated,
        ComplaintCategory category = ComplaintCategory.General) =>
        new("Operadora Exemplo", sector, category, "Cobrança", "Valor diferente do contratado.", registeredAt);

    public static Complaint Open(
        DateTimeOffset registeredAt,
        CompanySector sector = CompanySector.FederallyRegulated,
        ComplaintCategory category = ComplaintCategory.General) =>
        Complaint.Open(Guid.NewGuid(), Guid.NewGuid(), Details(registeredAt, sector, category), registeredAt).Value;

    public static ContactDetails Contact(ContactChannel channel, DateTimeOffset occurredAt) =>
        new(channel, occurredAt, "2026000123", null, null);

    public static StoredFile File() => new("print.png", "image/png", 10, new string('a', 64));
}