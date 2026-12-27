namespace Protocolai.Application.Evidences;

/// <param name="Content">Stream com suporte a reposicionamento.</param>
public sealed record EvidenceUpload(string FileName, Stream Content, string? Description)
{
    private const int MaxFileNameLength = 200;

    internal string? CleanDescription => string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();

    /// <summary>Nome sem caminho nem caracteres de controle. Usado só para exibição e download.</summary>
    internal string SafeFileName
    {
        get
        {
            var name = FileName[(FileName.LastIndexOfAny(['/', '\\']) + 1)..];
            var printable = string.Concat(name.Where(character => !char.IsControl(character))).Trim();
            return printable.Length switch
            {
                0 => "arquivo",
                > MaxFileNameLength => printable[^MaxFileNameLength..],
                _ => printable,
            };
        }
    }
}