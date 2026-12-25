using AphEscoteiro.Domain.Entities;

namespace AphEscoteiro.Application.Abstractions;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>Executa tudo em uma única transação.</summary>
    Task InTransactionAsync(Func<Task> action, CancellationToken ct);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct);
    void Add(User user);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct);
    void Add(RefreshToken token);
    Task RevokeSessionAsync(Guid sessionId, DateTime now, CancellationToken ct);
    Task RevokeAllAsync(Guid userId, Guid? exceptSessionId, DateTime now, CancellationToken ct);
    Task DeleteExpiredAsync(Guid userId, DateTime now, CancellationToken ct);
}

public interface IPasswordResetTokenRepository
{
    void Add(PasswordResetToken token);

    /// <summary>Consome o token (uso único) e devolve o usuário, ou null se inválido ou expirado.</summary>
    Task<Guid?> ConsumeAsync(string tokenHash, DateTime now, CancellationToken ct);
    Task DeleteAllAsync(Guid userId, CancellationToken ct);
}
