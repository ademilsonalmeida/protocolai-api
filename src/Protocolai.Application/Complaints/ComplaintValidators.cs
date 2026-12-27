using FluentValidation;

namespace Protocolai.Application.Complaints;

public abstract class ComplaintRequestRules<T> : AbstractValidator<T>
    where T : ComplaintRequest
{
    protected ComplaintRequestRules()
    {
        RuleFor(request => request.CompanyName).NotEmpty().MaximumLength(160);
        RuleFor(request => request.Sector).NotNull();
        RuleFor(request => request.Category).NotNull();
        RuleFor(request => request.Subject).NotEmpty().MaximumLength(160);
        RuleFor(request => request.Description).NotEmpty().MaximumLength(8000);
        RuleFor(request => request.RegisteredAt).NotNull();
    }
}

public sealed class ComplaintValidator : ComplaintRequestRules<ComplaintRequest>;

public sealed class OpenComplaintValidator : ComplaintRequestRules<OpenComplaintRequest>
{
    public OpenComplaintValidator() => RuleFor(request => request.Id).NotEqual(Guid.Empty);
}

public sealed class AddContactValidator : AbstractValidator<AddContactRequest>
{
    public AddContactValidator()
    {
        RuleFor(request => request.Id).NotEqual(Guid.Empty);
        RuleFor(request => request.Channel).NotNull();
        RuleFor(request => request.OccurredAt).NotNull();
        RuleFor(request => request.ProtocolNumber).MaximumLength(60);
        RuleFor(request => request.AttendantName).MaximumLength(120);
        RuleFor(request => request.Notes).MaximumLength(4000);
    }
}

public sealed class AnswerValidator : AbstractValidator<AnswerRequest>
{
    public AnswerValidator()
    {
        RuleFor(request => request.AnsweredAt).NotNull();
        RuleFor(request => request.Summary).NotEmpty().MaximumLength(4000);
    }
}

public sealed class OccurrenceValidator : AbstractValidator<OccurrenceRequest>
{
    public OccurrenceValidator() => RuleFor(request => request.OccurredAt).NotNull();
}

public sealed class ListComplaintsValidator : AbstractValidator<ListComplaintsRequest>
{
    public ListComplaintsValidator()
    {
        RuleFor(request => request.Page).InclusiveBetween(1, 10_000);
        RuleFor(request => request.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class UpcomingDeadlinesValidator : AbstractValidator<UpcomingDeadlinesRequest>
{
    public UpcomingDeadlinesValidator() => RuleFor(request => request.WithinDays).InclusiveBetween(1, 90);
}