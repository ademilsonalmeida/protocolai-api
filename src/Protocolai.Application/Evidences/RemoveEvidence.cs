using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Evidences;

public sealed class RemoveEvidence(
    IComplaintRepository complaints, IEvidenceStorage storage, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<Result> ExecuteAsync(
        Guid ownerId, Guid complaintId, Guid evidenceId, CancellationToken cancellationToken)
    {
        if (await complaints.FindAsync(complaintId, ownerId, cancellationToken) is not { } complaint)
        {
            return ComplaintErrors.NotFound;
        }

        if (complaint.RemoveEvidence(evidenceId, clock.GetUtcNow()) is { IsFailure: true } refusal)
        {
            return refusal;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsSuccess)
        {
            storage.Delete(new EvidenceLocation(ownerId, complaintId, evidenceId));
        }

        return saved;
    }
}