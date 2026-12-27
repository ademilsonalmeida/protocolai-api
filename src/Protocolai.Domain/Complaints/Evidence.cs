namespace Protocolai.Domain.Complaints;

public sealed record StoredFile(string FileName, string ContentType, long SizeInBytes, string Sha256);

/// <summary>Metadados de um arquivo anexado. O conteúdo fica no armazenamento de provas.</summary>
public sealed class Evidence
{
    private Evidence()
    {
    }

    internal Evidence(Guid id, StoredFile file, string? description, DateTimeOffset uploadedAt)
    {
        Id = id;
        FileName = file.FileName;
        ContentType = file.ContentType;
        SizeInBytes = file.SizeInBytes;
        Sha256 = file.Sha256;
        Description = description;
        UploadedAt = uploadedAt;
    }

    public Guid Id { get; private set; }

    public Guid ComplaintId { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long SizeInBytes { get; private set; }

    public string Sha256 { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DateTimeOffset UploadedAt { get; private set; }
}