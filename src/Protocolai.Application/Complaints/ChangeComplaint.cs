using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Complaints;

/// <summary>Mudanças em uma reclamação existente: carrega, aplica a regra do domínio, salva e devolve o estado novo.</summary>
public sealed class ChangeComplaint(IComplaintRepository complaints, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public Task<Result<ComplaintResponse>> UpdateAsync(
        Guid ownerId, Guid id, ComplaintRequest request, CancellationToken cancellationToken) =>
        ApplyAsync(ownerId, id, (complaint, now) => complaint.Update(request.ToDetails(), now), cancellationToken);

    public Task<Result<ComplaintResponse>> RegisterAnswerAsync(
        Guid ownerId, Guid id, AnswerRequest request, CancellationToken cancellationToken) =>
        ApplyAsync(
            ownerId,
            id,
            (complaint, now) => complaint.RegisterAnswer(request.AnsweredAt!.Value, request.Summary.Trim(), now),
            cancellationToken);

    public Task<Result<ComplaintResponse>> RegisterChargeSuspensionAsync(
        Guid ownerId, Guid id, OccurrenceRequest request, CancellationToken cancellationToken) =>
        ApplyAsync(
            ownerId,
            id,
            (complaint, now) => complaint.RegisterChargeSuspension(request.OccurredAt!.Value, now),
            cancellationToken);

    public Task<Result<ComplaintResponse>> RequestHistoryAsync(
        Guid ownerId, Guid id, OccurrenceRequest request, CancellationToken cancellationToken) =>
        ApplyAsync(
            ownerId, id, (complaint, now) => complaint.RequestHistory(request.OccurredAt!.Value, now), cancellationToken);

    public Task<Result<ComplaintResponse>> ReceiveHistoryAsync(
        Guid ownerId, Guid id, OccurrenceRequest request, CancellationToken cancellationToken) =>
        ApplyAsync(
            ownerId, id, (complaint, now) => complaint.ReceiveHistory(request.OccurredAt!.Value, now), cancellationToken);

    public Task<Result<ComplaintResponse>> ResolveAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        ApplyAsync(ownerId, id, (complaint, now) => complaint.Resolve(now), cancellationToken);

    public Task<Result<ComplaintResponse>> ReopenAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        ApplyAsync(ownerId, id, (complaint, now) => complaint.Reopen(now), cancellationToken);

    public Task<Result<ComplaintResponse>> RequestRecordingAsync(
        Guid ownerId, Guid id, Guid contactId, OccurrenceRequest request, CancellationToken cancellationToken) =>
        ApplyAsync(
            ownerId,
            id,
            (complaint, now) => complaint.RequestRecording(contactId, request.OccurredAt!.Value, now),
            cancellationToken);

    public Task<Result<ComplaintResponse>> RemoveContactAsync(
        Guid ownerId, Guid id, Guid contactId, CancellationToken cancellationToken) =>
        ApplyAsync(ownerId, id, (complaint, now) => complaint.RemoveContact(contactId, now), cancellationToken);

    private async Task<Result<ComplaintResponse>> ApplyAsync(
        Guid ownerId, Guid id, Func<Complaint, DateTimeOffset, Result> change, CancellationToken cancellationToken)
    {
        if (await complaints.FindAsync(id, ownerId, cancellationToken) is not { } complaint)
        {
            return ComplaintErrors.NotFound;
        }

        var now = clock.GetUtcNow();
        var changed = change(complaint, now);
        if (changed.IsFailure)
        {
            return changed.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? ComplaintResponse.From(complaint, now) : saved.Error;
    }
}