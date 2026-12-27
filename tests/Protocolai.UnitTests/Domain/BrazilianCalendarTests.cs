using Protocolai.Domain.LegalDeadlines;

namespace Protocolai.UnitTests.Domain;

public class BrazilianCalendarTests
{
    [Theory]
    [InlineData("2026-12-25", false)]
    [InlineData("2026-11-20", false)]
    [InlineData("2026-04-03", false)] // Sexta-feira Santa
    [InlineData("2027-03-26", false)] // Sexta-feira Santa
    [InlineData("2026-12-26", false)] // sábado
    [InlineData("2026-12-28", true)]
    public void IsBusinessDay_considers_weekends_and_national_holidays(string date, bool expected) =>
        BrazilianCalendar.IsBusinessDay(DateOnly.Parse(date, null)).ShouldBe(expected);

    [Fact]
    public void AddBusinessDays_skips_holidays_and_weekends_across_the_year() =>
        BrazilianCalendar.AddBusinessDays(new DateOnly(2026, 12, 24), 5).ShouldBe(new DateOnly(2027, 1, 4));

    [Fact]
    public void AddBusinessDays_rejects_non_positive_count() =>
        Should.Throw<ArgumentOutOfRangeException>(() => BrazilianCalendar.AddBusinessDays(new DateOnly(2026, 1, 1), 0));

    [Fact]
    public void DateOf_uses_sao_paulo_day_instead_of_utc_day() =>
        BrazilianCalendar.DateOf(new DateTimeOffset(2026, 11, 2, 1, 0, 0, TimeSpan.Zero))
            .ShouldBe(new DateOnly(2026, 11, 1));
}