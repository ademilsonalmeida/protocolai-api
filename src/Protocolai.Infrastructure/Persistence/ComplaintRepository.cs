using Microsoft.EntityFrameworkCore;
using Protocolai.Application.Abstractions;
using Protocolai.Domain.Complaints;

namespace Protocolai.Infrastructure.Persistence;

internal sealed class ComplaintRepository(ProtocolaiDbContext context) : IComplaintRepository
{
    public void Add(Complaint complaint) => context.Complaints.Add(complaint);

    public void Remove(Complaint complaint) => context.Complaints.Remove(complaint);

    public Task<Complaint?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        context.Complaints
            .Include(complaint => complaint.Contacts)
            .Include(complaint => complaint.Evidences)
            .AsSplitQuery()
            .FirstOrDefaultAsync(complaint => complaint.Id == id && complaint.OwnerId == ownerId, cancellationToken);

    public async Task<Page<Complaint>> ListAsync(
        Guid ownerId, ComplaintStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var matching = context.Complaints
            .AsNoTracking()
            .Where(complaint => complaint.OwnerId == ownerId && (status == null || complaint.Status == status));
        var total = await matching.CountAsync(cancellationToken);
        var items = await matching
            .OrderByDescending(complaint => complaint.RegisteredAt)
            .ThenBy(complaint => complaint.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(complaint => complaint.Contacts)
            .ToListAsync(cancellationToken);
        return new Page<Complaint>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<Complaint>> ListUnresolvedAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await context.Complaints
            .AsNoTracking()
            .Where(complaint => complaint.OwnerId == ownerId && complaint.Status != ComplaintStatus.Resolved)
            .Include(complaint => complaint.Contacts)
            .ToListAsync(cancellationToken);
}