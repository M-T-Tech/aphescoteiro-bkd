using AphEscoteiro.Domain.Entities.Abstractions;

namespace AphEscoteiro.Domain.Entities;

/// <summary>
/// Token de renovação de uso único. Cada login abre uma sessão (<see cref="SessionId"/>);
/// as renovações geram novos tokens na mesma sessão. Só o hash é guardado.
/// </summary>
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; private set; }
    public Guid SessionId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RotatedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private RefreshToken() { }

    public RefreshToken(Guid userId, Guid sessionId, string tokenHash, DateTime expiresAt)
    {
        UserId = userId;
        SessionId = sessionId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    public bool IsUsable(DateTime now) => RevokedAt is null && ExpiresAt > now;

    /// <summary>
    /// O token já trocado ainda vale por alguns instantes: se a resposta da renovação se perder
    /// na rede do acampamento, o app pode repetir a chamada sem perder a sessão.
    /// </summary>
    public bool WasReused(DateTime now, TimeSpan gracePeriod) => RotatedAt is { } rotated && now - rotated > gracePeriod;

    public void MarkRotated(DateTime now) => RotatedAt ??= now;
}
