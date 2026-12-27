namespace Protocolai.Application.Abstractions;

public sealed record EvidenceLocation(Guid OwnerId, Guid ComplaintId, Guid EvidenceId);

/// <summary>Guarda o conteúdo das provas. As remoções não falham: um resíduo é registrado em log para limpeza.</summary>
public interface IEvidenceStorage
{
    /// <summary>Grava o conteúdo e devolve o SHA-256 em hexadecimal minúsculo.</summary>
    Task<string> SaveAsync(EvidenceLocation location, Stream content, CancellationToken cancellationToken);

    /// <summary>Abre o conteúdo, ou devolve nulo se ele não existir.</summary>
    Stream? OpenRead(EvidenceLocation location);

    void Delete(EvidenceLocation location);

    void DeleteComplaint(Guid ownerId, Guid complaintId);

    void DeleteOwner(Guid ownerId);
}