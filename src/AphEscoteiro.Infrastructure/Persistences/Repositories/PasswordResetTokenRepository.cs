using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AphEscoteiro.Infrastructure.Persistences.Repositories;

public class PasswordResetTokenRepository(AppDbContext db) : IPasswordResetTokenRepository
{
    public void Add(PasswordResetToken token) => db.PasswordResetTokens.Add(token);

    public async Task<Guid?> ConsumeAsync(string tokenHash, DateTime now, CancellationToken ct)
    {
        var token = await db.PasswordResetTokens.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash && t.ExpiresAt > now, ct);
        if (token is null) return null;

        // Só quem de fato apagou a linha pode usar o token (duas chamadas simultâneas não passam).
        var deleted = await db.PasswordResetTokens.Where(t => t.Id == token.Id).ExecuteDeleteAsync(ct);
        return deleted == 1 ? token.UserId : null;
    }

    public Task DeleteAllAsync(Guid userId, CancellationToken ct) =>
        db.PasswordResetTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);
}
