namespace Protocolai.Application.Accounts;

public sealed record RegisterUserRequest(string Name, string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshSessionRequest(string RefreshToken);

public sealed record DeleteAccountRequest(string Password);

public sealed record SessionResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken);

public sealed record UserResponse(Guid Id, string Name, string Email, DateTimeOffset CreatedAt);