using Protocolai.Domain.Complaints;
using Protocolai.Domain.LegalDeadlines;
using static Protocolai.UnitTests.Domain.ComplaintFactory;

namespace Protocolai.UnitTests.Domain;

public class LegalDeadlineCalculatorTests
{
    [Theory]
    [InlineData(2026, 11, 1, "Decreto 11.034/2022, art. 13")]
    [InlineData(2026, 11, 2, "Decreto 13.135/2026, art. 21")]
    public void Response_deadline_cites_the_decree_in_force_at_registration(int year, int month, int day, string basis)
    {
        var complaint = Open(SaoPaulo(year, month, day));

        var deadline = Single(complaint, DeadlineKind.ProviderResponse, SaoPaulo(year, month, day, 11));

        deadline.LegalBasis.ShouldBe(basis);
        deadline.DueAt.ShouldBe(
            new DateTimeOffset(year, month, day, 23, 59, 59, TimeSpan.FromHours(-3)).AddDays(7));
    }

    [Theory]
    [InlineData(23, "Decreto 11.034/2022, art. 13")]
    [InlineData(24, "Decreto 13.135/2026, art. 21")]
    public void Decree_boundary_is_midnight_in_sao_paulo(int hoursAfterNovemberFirst, string basis)
    {
        var registeredAt = SaoPaulo(2026, 11, 1, 0).AddHours(hoursAfterNovemberFirst).ToUniversalTime();

        Single(Open(registeredAt), DeadlineKind.ProviderResponse, registeredAt).LegalBasis.ShouldBe(basis);
    }

    [Theory]
    [InlineData(ComplaintCategory.UndueCharge)]
    [InlineData(ComplaintCategory.UnsolicitedService)]
    public void Disputed_charge_must_be_suspended_within_48_hours_under_new_decree(ComplaintCategory category)
    {
        var registeredAt = SaoPaulo(2026, 11, 10);

        var deadline = Single(Open(registeredAt, category: category), DeadlineKind.ChargeSuspension, registeredAt);

        deadline.DueAt.ShouldBe(registeredAt.AddHours(48));
        deadline.LegalBasis.ShouldBe("Decreto 13.135/2026, art. 21, § 3º");
    }

    [Fact]
    public void Disputed_charge_under_previous_decree_has_no_numeric_deadline()
    {
        var registeredAt = SaoPaulo(2026, 10, 10);

        Kinds(Open(registeredAt, category: ComplaintCategory.UndueCharge), registeredAt)
            .ShouldBe([DeadlineKind.ProviderResponse]);
    }

    [Theory]
    [InlineData(2026, 10, 9, 2026, 10, 14)]  // cinco dias corridos
    [InlineData(2026, 12, 24, 2027, 1, 4)]   // cinco dias úteis, com Natal e Ano-Novo
    public void History_deadline_counts_days_as_each_decree_requires(int y, int m, int d, int dueY, int dueM, int dueD)
    {
        var requestedAt = SaoPaulo(y, m, d);
        var complaint = Open(requestedAt.AddDays(-1));
        complaint.RequestHistory(requestedAt, requestedAt).IsSuccess.ShouldBeTrue();

        BrazilianCalendar.DateOf(Single(complaint, DeadlineKind.HistoryDelivery, requestedAt).DueAt)
            .ShouldBe(new DateOnly(dueY, dueM, dueD));
    }

    [Theory]
    [InlineData(ContactChannel.Phone, 1, true)]
    [InlineData(ContactChannel.Chat, 1, false)]
    [InlineData(ContactChannel.Chat, 2, true)]
    [InlineData(ContactChannel.Messaging, 2, true)]
    [InlineData(ContactChannel.Email, 2, false)]
    [InlineData(ContactChannel.InPerson, 2, false)]
    public void Recording_retention_depends_on_channel_and_decree(ContactChannel channel, int novemberDay, bool expected)
    {
        var occurredAt = SaoPaulo(2026, 11, novemberDay);
        var complaint = Open(occurredAt);
        var contact = complaint.AddContact(Guid.NewGuid(), Contact(channel, occurredAt), occurredAt).Value;

        var retention = LegalDeadlineCalculator.Calculate(complaint, occurredAt)
            .SingleOrDefault(deadline => deadline.Kind == DeadlineKind.RecordingRetention);

        (retention is not null).ShouldBe(expected);
        if (retention is not null)
        {
            retention.ContactId.ShouldBe(contact.Id);
            BrazilianCalendar.DateOf(retention.DueAt).ShouldBe(new DateOnly(2026, 11, novemberDay).AddDays(90));
        }
    }

    [Theory]
    [InlineData(CompanySector.Other, 2026)]
    [InlineData(CompanySector.FederallyRegulated, 2021)]
    public void Uncovered_complaints_have_no_deadlines(CompanySector sector, int year)
    {
        var registeredAt = SaoPaulo(year, 12, 1);
        var complaint = Open(registeredAt, sector, ComplaintCategory.UndueCharge);
        complaint.AddContact(Guid.NewGuid(), Contact(ContactChannel.Phone, registeredAt), registeredAt);

        LegalDeadlineCalculator.Calculate(complaint, registeredAt).ShouldBeEmpty();
        LegalDeadlineCalculator.IsCoveredByDecree(complaint).ShouldBeFalse();
    }

    [Theory]
    [InlineData(2026, 11, 1, false)]
    [InlineData(2026, 11, 2, true)]
    public void Digital_financial_services_are_covered_only_by_the_new_decree(int y, int m, int d, bool covered) =>
        LegalDeadlineCalculator.IsCoveredByDecree(Open(SaoPaulo(y, m, d), CompanySector.DigitalFinancialService))
            .ShouldBe(covered);

    [Theory]
    [InlineData(0, DeadlineStatus.OnTrack)]
    [InlineData(6, DeadlineStatus.DueSoon)]
    [InlineData(8, DeadlineStatus.Overdue)]
    public void Pending_status_follows_the_clock(int daysLater, DeadlineStatus expected)
    {
        var registeredAt = SaoPaulo(2026, 11, 10);

        Single(Open(registeredAt), DeadlineKind.ProviderResponse, registeredAt.AddDays(daysLater))
            .Status.ShouldBe(expected);
    }

    [Fact]
    public void Deadline_is_overdue_only_after_the_last_second()
    {
        var complaint = Open(SaoPaulo(2026, 11, 10));
        var dueAt = BrazilianCalendar.EndOfDay(new DateOnly(2026, 11, 17));

        Single(complaint, DeadlineKind.ProviderResponse, dueAt).Status.ShouldBe(DeadlineStatus.DueSoon);
        Single(complaint, DeadlineKind.ProviderResponse, dueAt.AddSeconds(1)).Status.ShouldBe(DeadlineStatus.Overdue);
    }

    [Theory]
    [InlineData(3, DeadlineStatus.Fulfilled)]
    [InlineData(9, DeadlineStatus.FulfilledLate)]
    public void Answer_date_decides_whether_deadline_was_met(int answeredAfterDays, DeadlineStatus expected)
    {
        var registeredAt = SaoPaulo(2026, 11, 10);
        var now = registeredAt.AddDays(30);
        var complaint = Open(registeredAt);
        complaint.RegisterAnswer(registeredAt.AddDays(answeredAfterDays), "Negado.", now).IsSuccess.ShouldBeTrue();

        var deadline = Single(complaint, DeadlineKind.ProviderResponse, now);

        deadline.Status.ShouldBe(expected);
        deadline.IsPending.ShouldBeFalse();
    }

    private static LegalDeadline Single(Complaint complaint, DeadlineKind kind, DateTimeOffset now) =>
        LegalDeadlineCalculator.Calculate(complaint, now).Single(deadline => deadline.Kind == kind);

    private static DeadlineKind[] Kinds(Complaint complaint, DateTimeOffset now) =>
        [.. LegalDeadlineCalculator.Calculate(complaint, now).Select(deadline => deadline.Kind)];
}