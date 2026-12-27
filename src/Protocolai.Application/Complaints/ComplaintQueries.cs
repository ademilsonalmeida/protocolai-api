using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;
using Protocolai.Domain.LegalDeadlines;

namespace Protocolai.Application.Complaints;

public sealed class ComplaintQueries(IComplaintRepository complaints, TimeProvider clock)
{
    public async Task<Result<ComplaintResponse>> FindAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        await complaints.FindAsync(id, ownerId, cancellationToken) is { } complaint
            ? ComplaintResponse.From(complaint, clock.GetUtcNow())
            : ComplaintErrors.NotFound;

    public async Task<Page<ComplaintSummaryResponse>> ListAsync(
        Guid ownerId, ListComplaintsRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var page = await complaints.ListAsync(ownerId, request.Status, request.Page, request.PageSize, cancellationToken);
        return new Page<ComplaintSummaryResponse>(
            [.. page.Items.Select(complaint => ComplaintSummaryResponse.From(complaint, now))],
            page.PageNumber,
            page.PageSize,
            page.TotalItems);
    }

    /// <summary>Prazos vencidos ou que vencem na janela, nas reclamações ainda não resolvidas.</summary>
    public async Task<IReadOnlyList<UpcomingDeadlineResponse>> ListUpcomingDeadlinesAsync(
        Guid ownerId, UpcomingDeadlinesRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var limit = now.AddDays(request.WithinDays);
        var unresolved = await complaints.ListUnresolvedAsync(ownerId, cancellationToken);
        return
        [
            .. from complaint in unresolved
               from deadline in LegalDeadlineCalculator.Calculate(complaint, now)
               where deadline.IsPending && deadline.DueAt <= limit && IsActionable(deadline)
               orderby deadline.DueAt
               select new UpcomingDeadlineResponse(
                   complaint.Id, complaint.CompanyName, complaint.Subject, DeadlineResponse.From(deadline)),
        ];
    }

    // Depois dos 90 dias a empresa já pode ter apagado a gravação: não há mais o que cobrar.
    private static bool IsActionable(LegalDeadline deadline) =>
        deadline is not { Kind: DeadlineKind.RecordingRetention, Status: DeadlineStatus.Overdue };
}