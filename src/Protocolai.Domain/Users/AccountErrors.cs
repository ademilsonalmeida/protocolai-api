using Protocolai.Domain.Common;

namespace Protocolai.Domain.Users;

public static class AccountErrors
{
    public static readonly Error EmailAlreadyRegistered =
        new("EMAIL_ALREADY_REGISTERED", "Já existe uma conta com este e-mail.", ErrorType.Conflict, "email");

    public static readonly Error InvalidCredentials =
        new("INVALID_CREDENTIALS", "E-mail ou senha inválidos.", ErrorType.Unauthorized);

    public static readonly Error InvalidRefreshToken =
        new("INVALID_REFRESH_TOKEN", "Sessão inválida ou expirada. Entre novamente.", ErrorType.Unauthorized);

    public static readonly Error NotFound =
        new("USER_NOT_FOUND", "Usuário não encontrado.", ErrorType.NotFound);
}