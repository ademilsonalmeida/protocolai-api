using Protocolai.Domain.Common;

namespace Protocolai.Application.Abstractions;

public interface IUnitOfWork
{
    /// <summary>
    /// Confirma as mudanças. Devolve <see cref="PersistenceErrors.ConcurrentUpdate"/> ou
    /// <see cref="PersistenceErrors.DuplicateKey"/> quando outra operação venceu a disputa.
    /// </summary>
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Esquece tudo o que foi carregado ou alterado, para reler o estado atual após uma disputa perdida.</summary>
    void DiscardChanges();
}