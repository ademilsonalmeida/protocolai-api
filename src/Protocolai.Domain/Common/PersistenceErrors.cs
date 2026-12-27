namespace Protocolai.Domain.Common;

public static class PersistenceErrors
{
    public static readonly Error ConcurrentUpdate =
        new("CONCURRENT_UPDATE", "O registro foi alterado por outra operação. Recarregue e tente novamente.", ErrorType.Conflict);

    public static readonly Error DuplicateKey =
        new("DUPLICATE_KEY", "Já existe um registro com este identificador.", ErrorType.Conflict);
}