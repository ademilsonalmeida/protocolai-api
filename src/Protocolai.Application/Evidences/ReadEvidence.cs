using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Evidences;

public sealed record EvidenceContent(Stream Content, string ContentType, string FileName);

public sealed class ReadEvidence(IComplaintRepository complaints, IEvidenceStorage storage)
{
    /// <summary>Abre o conteúdo de uma prova. Quem chama fecha o stream.</summary>
    public async Task<Result<EvidenceContent>> ExecuteAsync(
        Guid ownerId, Guid complaintId, Guid evidenceId, CancellationToken cancellationToken)
    {
        var complaint = await complaints.FindAsync(complaintId, ownerId, cancellationToken);
        if (complaint?.Evidences.FirstOrDefault(evidence => evidence.Id == evidenceId) is not { } evidence)
        {
            return ComplaintErrors.EvidenceNotFound;
        }

        var location = new EvidenceLocation(ownerId, complaintId, evidenceId);
        var content = storage.OpenRead(location)
            ?? throw new InvalidOperationException($"Evidence {evidenceId} is registered but its content is missing.");
        return new EvidenceContent(content, evidence.ContentType, evidence.FileName);
    }
}