using Protocolai.Domain.Complaints;

namespace Protocolai.Domain.LegalDeadlines;

/// <summary>
/// Regras de um decreto do SAC durante a sua vigência. Um novo decreto é uma nova
/// entrada em <see cref="All"/>; fatos antigos continuam regidos pelo decreto da época.
/// </summary>
/// <example><c>SacDecree.InForceOn(new DateOnly(2026, 11, 2))?.Name // "Decreto 13.135/2026"</c></example>
public sealed record SacDecree
{
    private const int ResponseDays = 7;
    private const int HistoryDays = 5;
    private const int RecordingDays = 90;

    // Publicado em 06/04/2022, em vigor após 180 dias (art. 18).
    private static readonly SacDecree Decree11034 = new()
    {
        Name = "Decreto 11.034/2022",
        EffectiveFrom = new DateOnly(2022, 10, 3),
        CoveredSectors = [CompanySector.FederallyRegulated],
        RecordedChannels = [ContactChannel.Phone],
        ResponseArticle = "art. 13",
        HistoryArticle = "art. 12, § 2º",
        RecordingArticle = "art. 12, § 3º",
        HistoryCountsBusinessDays = false,
    };

    // Publicado em 13/10/2026, em vigor após 20 dias (art. 25).
    private static readonly SacDecree Decree13135 = new()
    {
        Name = "Decreto 13.135/2026",
        EffectiveFrom = new DateOnly(2026, 11, 2),
        CoveredSectors = [CompanySector.FederallyRegulated, CompanySector.DigitalFinancialService],
        RecordedChannels = [ContactChannel.Phone, ContactChannel.Chat, ContactChannel.Messaging],
        ResponseArticle = "art. 21",
        HistoryArticle = "art. 18, § 4º, I",
        RecordingArticle = "art. 19",
        HistoryCountsBusinessDays = true,
        ChargeSuspension = (TimeSpan.FromHours(48), "art. 21, § 3º"),
    };

    private static readonly SacDecree[] All = [Decree13135, Decree11034];

    private SacDecree()
    {
    }

    public required string Name { get; init; }

    public required DateOnly EffectiveFrom { get; init; }

    public required IReadOnlyList<CompanySector> CoveredSectors { get; init; }

    private IReadOnlyList<ContactChannel> RecordedChannels { get; init; } = [];

    private string ResponseArticle { get; init; } = string.Empty;

    private string HistoryArticle { get; init; } = string.Empty;

    private string RecordingArticle { get; init; } = string.Empty;

    private bool HistoryCountsBusinessDays { get; init; }

    private (TimeSpan Limit, string Article)? ChargeSuspension { get; init; }

    public static SacDecree? InForceOn(DateOnly date) =>
        All.FirstOrDefault(decree => decree.EffectiveFrom <= date);

    public bool Covers(CompanySector sector) => CoveredSectors.Contains(sector);

    internal bool RequiresRecordingOf(ContactChannel channel) => RecordedChannels.Contains(channel);

    internal (DateTimeOffset DueAt, string LegalBasis) ResponseDue(DateTimeOffset registeredAt) =>
        (EndOfCalendarDays(registeredAt, ResponseDays), Cite(ResponseArticle));

    internal (DateTimeOffset DueAt, string LegalBasis)? ChargeSuspensionDue(DateTimeOffset registeredAt) =>
        ChargeSuspension is { } rule ? (registeredAt + rule.Limit, Cite(rule.Article)) : null;

    internal (DateTimeOffset DueAt, string LegalBasis) HistoryDue(DateTimeOffset requestedAt)
    {
        var dueAt = HistoryCountsBusinessDays
            ? BrazilianCalendar.EndOfDay(
                BrazilianCalendar.AddBusinessDays(BrazilianCalendar.DateOf(requestedAt), HistoryDays))
            : EndOfCalendarDays(requestedAt, HistoryDays);
        return (dueAt, Cite(HistoryArticle));
    }

    internal (DateTimeOffset DueAt, string LegalBasis) RecordingDue(DateTimeOffset contactedAt) =>
        (EndOfCalendarDays(contactedAt, RecordingDays), Cite(RecordingArticle));

    private static DateTimeOffset EndOfCalendarDays(DateTimeOffset start, int days) =>
        BrazilianCalendar.EndOfDay(BrazilianCalendar.DateOf(start).AddDays(days));

    private string Cite(string article) => $"{Name}, {article}";
}