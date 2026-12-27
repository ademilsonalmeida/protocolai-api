using Protocolai.Domain.Complaints;
using static Protocolai.UnitTests.Domain.ComplaintFactory;

namespace Protocolai.UnitTests.Domain;

public class ComplaintTests
{
    private static readonly DateTimeOffset RegisteredAt = SaoPaulo(2026, 11, 10);
    private static readonly DateTimeOffset Now = RegisteredAt.AddDays(5);

    [Fact]
    public void Open_rejects_future_registration()
    {
        var result = Complaint.Open(Guid.NewGuid(), Guid.NewGuid(), Details(Now.AddMinutes(1)), Now);

        result.Error.Code.ShouldBe("DATE_IN_FUTURE");
        result.Error.Field.ShouldBe("registeredAt");
    }

    [Fact]
    public void Resolved_complaint_refuses_every_change()
    {
        var complaint = Open(RegisteredAt, category: ComplaintCategory.UndueCharge);
        var contactId = complaint.AddContact(Guid.NewGuid(), Contact(ContactChannel.Phone, RegisteredAt), Now).Value.Id;
        var evidenceId = complaint.AddEvidence(Guid.NewGuid(), File(), null, Now).Value.Id;
        complaint.RequestHistory(RegisteredAt, Now);
        complaint.Resolve(Now).IsSuccess.ShouldBeTrue();

        string[] codes =
        [
            complaint.Update(Details(RegisteredAt), Now).Error.Code,
            complaint.RegisterAnswer(Now, "Ok", Now).Error.Code,
            complaint.RegisterChargeSuspension(Now, Now).Error.Code,
            complaint.RequestHistory(Now, Now).Error.Code,
            complaint.ReceiveHistory(Now, Now).Error.Code,
            complaint.AddContact(Guid.NewGuid(), Contact(ContactChannel.Chat, Now), Now).Error.Code,
            complaint.RemoveContact(contactId, Now).Error.Code,
            complaint.RequestRecording(contactId, Now, Now).Error.Code,
            complaint.AddEvidence(Guid.NewGuid(), File(), null, Now).Error.Code,
            complaint.RemoveEvidence(evidenceId, Now).Error.Code,
            complaint.Resolve(Now).Error.Code,
        ];

        codes.ShouldAllBe(code => code == "COMPLAINT_RESOLVED");
    }

    [Fact]
    public void Reopen_restores_the_status_before_resolution()
    {
        var complaint = Open(RegisteredAt);
        complaint.Reopen(Now).Error.Code.ShouldBe("COMPLAINT_NOT_RESOLVED");
        complaint.RegisterAnswer(Now, "Negado.", Now);
        complaint.Resolve(Now);

        complaint.Reopen(Now).IsSuccess.ShouldBeTrue();

        complaint.Status.ShouldBe(ComplaintStatus.Answered);
        complaint.ResolvedAt.ShouldBeNull();
    }

    [Fact]
    public void Answer_cannot_precede_registration() =>
        Open(RegisteredAt).RegisterAnswer(RegisteredAt.AddMinutes(-1), "Ok", Now).Error.Code.ShouldBe("DATE_OUT_OF_ORDER");

    [Fact]
    public void Update_cannot_move_registration_after_answer()
    {
        var complaint = Open(RegisteredAt);
        complaint.RegisterAnswer(RegisteredAt.AddDays(1), "Ok", Now);

        complaint.Update(Details(RegisteredAt.AddDays(2)), Now).Error.Field.ShouldBe("registeredAt");
    }

    [Fact]
    public void Charge_suspension_requires_a_disputed_charge() =>
        Open(RegisteredAt).RegisterChargeSuspension(Now, Now).Error.Code.ShouldBe("CHARGE_NOT_DISPUTED");

    [Fact]
    public void New_history_request_clears_previous_receipt()
    {
        var complaint = Open(RegisteredAt);
        complaint.ReceiveHistory(Now, Now).Error.Code.ShouldBe("HISTORY_NOT_REQUESTED");
        complaint.RequestHistory(RegisteredAt, Now);
        complaint.ReceiveHistory(RegisteredAt.AddDays(1), Now).IsSuccess.ShouldBeTrue();

        complaint.RequestHistory(RegisteredAt.AddDays(2), Now);

        complaint.HistoryReceivedAt.ShouldBeNull();
    }

    [Fact]
    public void Evidence_limit_is_enforced()
    {
        var complaint = Open(RegisteredAt);
        for (var i = 0; i < Complaint.MaxEvidences; i++)
        {
            complaint.AddEvidence(Guid.NewGuid(), File(), null, Now).IsSuccess.ShouldBeTrue();
        }

        complaint.AddEvidence(Guid.NewGuid(), File(), null, Now).Error.Code.ShouldBe("EVIDENCE_LIMIT_REACHED");
    }
}