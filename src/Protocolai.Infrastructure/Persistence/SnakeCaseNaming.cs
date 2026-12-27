using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Protocolai.Infrastructure.Persistence;

/// <summary>Nomeia colunas em snake_case, para que consultas manuais no PostgreSQL dispensem aspas.</summary>
internal static partial class SnakeCaseNaming
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetDeclaredProperties()))
        {
            // "xmin" é coluna de sistema e já tem o nome correto.
            if (property.FindAnnotation(RelationalAnnotationNames.ColumnName) is null)
            {
                property.SetColumnName(WordBoundary().Replace(property.Name, "$1_$2").ToLowerInvariant());
            }
        }
    }

    [GeneratedRegex("([a-z0-9])([A-Z])")]
    private static partial Regex WordBoundary();
}