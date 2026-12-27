using Protocolai.Application.Abstractions;
using Protocolai.Domain.Common;
using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Complaints;

public sealed class AddContact(IComplaintRepository complaints, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<Result<Creation<ContactResponse>>> ExecuteAsync(
        Guid ownerId, Guid complaintId, AddContactRequest request, CancellationToken cancellationToken)
    {
        if (await complaints.FindAsync(complaintId, ownerId, cancellationToken) is not { } complaint)
        {
            return ComplaintErrors.NotFound;
        }

        var contactId = request.Id ?? Guid.CreateVersion7();
        if (FindExisting(complaint, contactId) is { } existing)
        {
            return existing;
        }

        var added = complaint.AddContact(contactId, request.ToDetails(), clock.GetUtcNow());
        if (added.IsFailure)
        {
            return added.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess
            ? new Creation<ContactResponse>(ContactResponse.From(added.Value), WasCreated: true)
            : await ResolveConflictAsync(ownerId, complaintId, contactId, saved.Error, cancellationToken);
    }

    // Um reenvio simultâneo do mesmo contato não é erro: devolve o que a outra chamada gravou.
    private async Task<Result<Creation<ContactResponse>>> ResolveConflictAsync(
        Guid ownerId, Guid complaintId, Guid contactId, Error error, CancellationToken cancellationToken)
    {
        unitOfWork.DiscardChanges();
        var current = await complaints.FindAsync(complaintId, ownerId, cancellationToken);
        if (current is not null && FindExisting(current, contactId) is { } existing)
        {
            return existing;
        }

        return error == PersistenceErrors.DuplicateKey ? ComplaintErrors.IdAlreadyInUse : error;
    }

    private static Creation<ContactResponse>? FindExisting(Complaint complaint, Guid contactId) =>
        complaint.Contacts.FirstOrDefault(contact => contact.Id == contactId) is { } contact
            ? new Creation<ContactResponse>(ContactResponse.From(contact), WasCreated: false)
            : null;
}