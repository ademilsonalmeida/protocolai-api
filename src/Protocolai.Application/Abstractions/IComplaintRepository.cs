using Protocolai.Domain.Complaints;

namespace Protocolai.Application.Abstractions;

public sealed record Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalItems);

/// <summary>Toda consulta exige o dono: uma reclamação alheia é tratada como inexistente.</summary>
public interface IComplaintRepository
{
    void Add(Complaint complaint);

    void Remove(Complaint complaint);

    /// <summary>Carrega a reclamação com contatos e provas, pronta para ser alterada.</summary>
    Task<Complaint?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Lista com contatos, para o cálculo de prazos. Não carrega provas.</summary>
    Task<Page<Complaint>> ListAsync(
        Guid ownerId, ComplaintStatus? status, int page, int pageSize, CancellationToken cancellationToken);

    /// <summary>Todas as não resolvidas do dono, com contatos.</summary>
    Task<IReadOnlyList<Complaint>> ListUnresolvedAsync(Guid ownerId, CancellationToken cancellationToken);
}