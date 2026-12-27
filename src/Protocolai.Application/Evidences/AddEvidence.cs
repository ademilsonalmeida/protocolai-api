using Protocolai.Application.Abstractions;
using Protocolai.Application.Complaints;
using Protocolai.Application.Files;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Evidences;

public sealed class AddEvidence(
    IComplaintRepository complaints, IEvidenceStorage storage, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public const long MaxSizeInBytes = 10 * 1024 * 1024;

    public async Task<Result<EvidenceResponse>> ExecuteAsync(
        Guid ownerId, Guid complaintId, EvidenceUpload upload, CancellationToken cancellationToken)
    {
        if (await complaints.FindAsync(complaintId, ownerId, cancellationToken) is not { } complaint)
        {
            return ComplaintErrors.NotFound;
        }

        if (complaint.CheckCanAddEvidence() is { IsFailure: true } refusal)
        {
            return refusal.Error;
        }

        var contentType = await CheckContentAsync(upload.Content, cancellationToken);
        return contentType.IsSuccess
            ? await StoreAsync(complaint, upload, contentType.Value, cancellationToken)
            : contentType.Error;
    }

    private static async Task<Result<string>> CheckContentAsync(Stream content, CancellationToken cancellationToken)
    {
        if (content.Length == 0)
        {
            return FileErrors.Empty;
        }

        if (content.Length > MaxSizeInBytes)
        {
            return FileErrors.TooLarge(MaxSizeInBytes);
        }

        return await FileSignature.DetectAsync(content, cancellationToken) is { } contentType
            ? contentType
            : FileErrors.Unsupported("PNG, JPEG, WebP, PDF, MP3, M4A ou OGG");
    }

    private async Task<Result<EvidenceResponse>> StoreAsync(
        Complaint complaint, EvidenceUpload upload, string contentType, CancellationToken cancellationToken)
    {
        var location = new EvidenceLocation(complaint.OwnerId, complaint.Id, Guid.CreateVersion7());
        var isSaved = false;
        try
        {
            var sha256 = await storage.SaveAsync(location, upload.Content, cancellationToken);
            var file = new StoredFile(upload.SafeFileName, contentType, upload.Content.Length, sha256);
            var added = complaint.AddEvidence(location.EvidenceId, file, upload.CleanDescription, clock.GetUtcNow());
            if (added.IsFailure)
            {
                return added.Error;
            }

            var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
            isSaved = saved.IsSuccess;
            return isSaved ? EvidenceResponse.From(added.Value) : saved.Error;
        }
        finally
        {
            if (!isSaved)
            {
                storage.Delete(location);
            }
        }
    }
}