using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Complaints;

public sealed class DeleteComplaint(IComplaintRepository complaints, IEvidenceStorage storage, IUnitOfWork unitOfWork)
{
    public async Task<Result> ExecuteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        if (await complaints.FindAsync(id, ownerId, cancellationToken) is not { } complaint)
        {
            return ComplaintErrors.NotFound;
        }

        complaints.Remove(complaint);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsSuccess)
        {
            storage.DeleteComplaint(ownerId, id);
        }

        return saved;
    }
}