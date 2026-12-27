using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;
using Protocolai.Domain.LegalDeadlines;
using Protocolai.Domain.Users;

namespace Protocolai.Application.Dossiers;

public sealed class GenerateDossier(
    IComplaintRepository complaints, IUserRepository users, IDossierRenderer renderer, TimeProvider clock)
{
    public async Task<Result<byte[]>> ExecuteAsync(Guid ownerId, Guid complaintId, CancellationToken cancellationToken)
    {
        if (await users.FindAsync(ownerId, cancellationToken) is not { } consumer)
        {
            return AccountErrors.NotFound;
        }

        return await complaints.FindAsync(complaintId, ownerId, cancellationToken) is { } complaint
            ? renderer.Render(Compose(complaint, consumer, clock.GetUtcNow()))
            : ComplaintErrors.NotFound;
    }

    private static DossierContent Compose(Complaint complaint, User consumer, DateTimeOffset now) => new(
        consumer.Name,
        complaint.CompanyName,
        complaint.Subject,
        DossierLabels.Of(complaint.Category),
        DossierLabels.Of(complaint.Status),
        complaint.Description,
        DossierTimeline.Of(complaint),
        [
            .. LegalDeadlineCalculator.Calculate(complaint, now).Select(deadline => new DossierDeadline(
                DossierLabels.Of(deadline.Kind), deadline.LegalBasis, deadline.DueAt, DossierLabels.Of(deadline))),
        ],
        [
            .. complaint.Evidences.OrderBy(evidence => evidence.UploadedAt).Select(evidence => new DossierEvidence(
                evidence.FileName, evidence.Description, evidence.UploadedAt, evidence.Sha256)),
        ],
        now);
}