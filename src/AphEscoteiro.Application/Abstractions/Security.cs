namespace AphEscoteiro.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hash, string password);
}

public record AccessToken(string Value, DateTime ExpiresAt);

public interface ITokenService
{
    TimeSpan RefreshTokenLifetime { get; }
    AccessToken CreateAccessToken(Guid userId, Guid sessionId);

    /// <summary>Token aleatório e opaco (renovação de sessão, redefinição de senha).</summary>
    string CreateOpaqueToken();
    string HashToken(string token);
}

public interface IEmailSender
{
    Task SendPasswordResetAsync(string email, string token, CancellationToken ct);
}
