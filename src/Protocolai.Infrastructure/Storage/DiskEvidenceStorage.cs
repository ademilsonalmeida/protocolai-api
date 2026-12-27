using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Protocolai.Application.Abstractions;

namespace Protocolai.Infrastructure.Storage;

public sealed class EvidenceStorageOptions
{
    public const string SectionName = "EvidenceStorage";

    /// <summary>Pasta das provas. Em contêiner, deve apontar para um volume persistente.</summary>
    [Required]
    public string RootPath { get; init; } = string.Empty;
}

/// <summary>Guarda cada prova em <c>raiz/dono/reclamação/prova</c>. Nada vindo do usuário entra no caminho.</summary>
internal sealed partial class DiskEvidenceStorage(
    IOptions<EvidenceStorageOptions> options, ILogger<DiskEvidenceStorage> logger) : IEvidenceStorage
{
    public async Task<string> SaveAsync(EvidenceLocation location, Stream content, CancellationToken cancellationToken)
    {
        var path = PathOf(location);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var hash = SHA256.Create();
        await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        await using (var hashing = new CryptoStream(file, hash, CryptoStreamMode.Write))
        {
            await content.CopyToAsync(hashing, cancellationToken);
        }

        return Convert.ToHexStringLower(hash.Hash!);
    }

    public Stream? OpenRead(EvidenceLocation location)
    {
        var path = PathOf(location);
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    public void Delete(EvidenceLocation location) => TryDelete(PathOf(location), File.Delete);

    public void DeleteComplaint(Guid ownerId, Guid complaintId) =>
        TryDelete(Path.Combine(OwnerPath(ownerId), Name(complaintId)), DeleteFolder);

    public void DeleteOwner(Guid ownerId) => TryDelete(OwnerPath(ownerId), DeleteFolder);

    private static void DeleteFolder(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private static string Name(Guid id) => id.ToString("N");

    // O registro no banco já foi confirmado; falhar aqui faria o usuário repetir uma ação concluída.
    private void TryDelete(string path, Action<string> delete)
    {
        try
        {
            delete(path);
        }
        catch (DirectoryNotFoundException)
        {
            // Nada foi gravado neste caminho: o estado desejado já existe.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogOrphanedContent(exception, path);
        }
    }

    private string OwnerPath(Guid ownerId) => Path.Combine(Path.GetFullPath(options.Value.RootPath), Name(ownerId));

    private string PathOf(EvidenceLocation location) =>
        Path.Combine(OwnerPath(location.OwnerId), Name(location.ComplaintId), Name(location.EvidenceId));

    [LoggerMessage(LogLevel.Error, "Evidence content could not be deleted and must be removed manually: {Path}")]
    private partial void LogOrphanedContent(Exception exception, string path);
}