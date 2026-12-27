namespace Protocolai.Domain.LegalDeadlines;

/// <summary>
/// Contagem de prazos no fuso de São Paulo. Considera somente feriados nacionais:
/// feriados estaduais e municipais dependem do endereço, que o domínio não conhece.
/// </summary>
/// <example><c>BrazilianCalendar.EndOfDay(BrazilianCalendar.AddBusinessDays(requestDate, 5))</c></example>
public static class BrazilianCalendar
{
    public static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    private static readonly (int Month, int Day)[] FixedHolidays =
        [(1, 1), (4, 21), (5, 1), (9, 7), (10, 12), (11, 2), (11, 15), (11, 20), (12, 25)];

    public static DateOnly DateOf(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, TimeZone).DateTime);

    public static DateTimeOffset EndOfDay(DateOnly date)
    {
        var local = date.ToDateTime(new TimeOnly(23, 59, 59));
        return new DateTimeOffset(local, TimeZone.GetUtcOffset(local));
    }

    public static DateOnly AddBusinessDays(DateOnly start, int businessDays)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(businessDays);

        var date = start;
        while (businessDays > 0)
        {
            date = date.AddDays(1);
            if (IsBusinessDay(date))
            {
                businessDays--;
            }
        }

        return date;
    }

    public static bool IsBusinessDay(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !IsNationalHoliday(date);

    private static bool IsNationalHoliday(DateOnly date) =>
        FixedHolidays.Contains((date.Month, date.Day)) || date == EasterSunday(date.Year).AddDays(-2);

    // Algoritmo gregoriano anônimo (Meeus/Jones/Butcher).
    private static DateOnly EasterSunday(int year)
    {
        var goldenNumber = year % 19;
        var century = year / 100;
        var yearOfCentury = year % 100;
        var moonCorrection = (century - ((century + 8) / 25) + 1) / 3;
        var epact = ((19 * goldenNumber) + century - (century / 4) - moonCorrection + 15) % 30;
        var weekdayOffset = (32 + (2 * (century % 4)) + (2 * (yearOfCentury / 4)) - epact - (yearOfCentury % 4)) % 7;
        var lateMoonCorrection = (goldenNumber + (11 * epact) + (22 * weekdayOffset)) / 451;
        var monthAndDay = epact + weekdayOffset - (7 * lateMoonCorrection) + 114;
        return new DateOnly(year, monthAndDay / 31, (monthAndDay % 31) + 1);
    }
}