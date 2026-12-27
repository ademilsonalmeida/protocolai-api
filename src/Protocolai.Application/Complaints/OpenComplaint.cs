using Microsoft.Extensions.Logging;
using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Complaints;

public sealed partial class OpenComplaint(
    IComplaintRepository complaints, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<OpenComplaint> logger)
{
    public async Task<Result<Creation<ComplaintResponse>>> ExecuteAsync(
        Guid ownerId, OpenComplaintRequest request, CancellationToken cancellationToken)
    {
        var id = request.Id ?? Guid.CreateVersion7();
        if (request.Id is not null && await FindExistingAsync(id, ownerId, cancellationToken) is { } existing)
        {
            return existing;
        }

        var now = clock.GetUtcNow();
        var opened = Complaint.Open(id, ownerId, request.ToDetails(), now);
        if (opened.IsFailure)
        {
            return opened.Error;
        }

        complaints.Add(opened.Value);
        if (await unitOfWork.SaveChangesAsync(cancellationToken) is { IsFailure: true })
        {
            return await ResolveDuplicateAsync(id, ownerId, cancellationToken);
        }

        LogComplaintOpened(id, request.Sector!.Value, request.Category!.Value);
        return new Creation<ComplaintResponse>(ComplaintResponse.From(opened.Value, now), WasCreated: true);
    }

    // O id existe: é um reenvio simultâneo do mesmo dono ou pertence a outra pessoa.
    private async Task<Result<Creation<ComplaintResponse>>> ResolveDuplicateAsync(
        Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        unitOfWork.DiscardChanges();
        return await FindExistingAsync(id, ownerId, cancellationToken) is { } existing
            ? existing
            : ComplaintErrors.IdAlreadyInUse;
    }

    private async Task<Creation<ComplaintResponse>?> FindExistingAsync(
        Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        await complaints.FindAsync(id, ownerId, cancellationToken) is { } complaint
            ? new Creation<ComplaintResponse>(ComplaintResponse.From(complaint, clock.GetUtcNow()), WasCreated: false)
            : null;

    [LoggerMessage(LogLevel.Information, "Complaint opened {ComplaintId} {Sector} {Category}")]
    private partial void LogComplaintOpened(Guid complaintId, CompanySector sector, ComplaintCategory category);
}