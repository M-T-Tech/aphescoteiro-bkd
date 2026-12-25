using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Common;
using AphEscoteiro.Domain.Entities;

namespace AphEscoteiro.Application.Auth;

public class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IPasswordResetTokenRepository resetTokens,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokens,
    IEmailSender emailSender,
    TimeProvider clock)
{
    public const int MinimumPasswordLength = 8;
    public const int MaximumPasswordLength = 128;
    public static readonly TimeSpan RefreshGracePeriod = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan PasswordResetLifetime = TimeSpan.FromMinutes(30);

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
            throw AppErrors.Validation("Informe e-mail e senha.");
        if (request.Password.Length > MaximumPasswordLength) throw AppErrors.InvalidCredentials();

        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email), ct);
        if (user is null)
        {
            // Mesmo custo de um login real, para o tempo de resposta não revelar quais e-mails existem.
            passwordHasher.Hash(request.Password);
            throw AppErrors.InvalidCredentials();
        }
        if (!passwordHasher.Verify(user.PasswordHash, request.Password)) throw AppErrors.InvalidCredentials();

        await refreshTokens.DeleteExpiredAsync(user.Id, Now, ct);
        var issued = IssueTokens(user.Id, Guid.NewGuid());
        await unitOfWork.SaveChangesAsync(ct);
        return new LoginResponse(issued.AccessToken, issued.RefreshToken, issued.ExpiresAt, UserResponse.From(user));
    }

    public async Task<TokensResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct)
    {
        var current = await FindRefreshTokenAsync(request.RefreshToken, ct);
        if (current is null || !current.IsUsable(Now)) throw AppErrors.Unauthorized();

        if (current.WasReused(Now, RefreshGracePeriod))
        {
            // Token antigo reapresentado: possível roubo. Encerra a sessão inteira.
            await refreshTokens.RevokeSessionAsync(current.SessionId, Now, ct);
            throw AppErrors.Unauthorized();
        }

        current.MarkRotated(Now);
        var issued = IssueTokens(current.UserId, current.SessionId);
        await unitOfWork.SaveChangesAsync(ct);
        return issued;
    }

    public async Task LogoutAsync(RefreshTokenRequest request, CancellationToken ct)
    {
        var current = await FindRefreshTokenAsync(request.RefreshToken, ct);
        if (current is not null) await refreshTokens.RevokeSessionAsync(current.SessionId, Now, ct);
    }

    /// <summary>Nunca informa se o e-mail existe.</summary>
    public async Task RequestPasswordResetAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email)) throw AppErrors.Validation("Informe o e-mail.");

        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email), ct);
        if (user is null) return;

        var token = tokens.CreateOpaqueToken();
        await unitOfWork.InTransactionAsync(async () =>
        {
            await resetTokens.DeleteAllAsync(user.Id, ct);
            resetTokens.Add(new PasswordResetToken(user.Id, tokens.HashToken(token), Now + PasswordResetLifetime));
            await unitOfWork.SaveChangesAsync(ct);
        }, ct);
        await emailSender.SendPasswordResetAsync(user.Email, token, ct);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        ValidateNewPassword(request.NewPassword);
        await unitOfWork.InTransactionAsync(async () =>
        {
            var userId = string.IsNullOrEmpty(request.Token)
                ? null
                : await resetTokens.ConsumeAsync(tokens.HashToken(request.Token), Now, ct);
            var user = userId is { } id ? await users.GetByIdAsync(id, ct) : null;
            if (user is null) throw AppErrors.InvalidResetToken();

            await SetPasswordAsync(user, request.NewPassword!, keepSessionId: null, ct);
        }, ct);
    }

    public async Task<UserResponse> GetProfileAsync(Guid userId, CancellationToken ct) =>
        UserResponse.From(await GetUserAsync(userId, ct));

    /// <summary>Troca a senha e encerra as outras sessões; a do aparelho atual continua.</summary>
    public async Task ChangePasswordAsync(Guid userId, Guid sessionId, ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await GetUserAsync(userId, ct);

        if (string.IsNullOrEmpty(request.CurrentPassword) || request.CurrentPassword.Length > MaximumPasswordLength
            || !passwordHasher.Verify(user.PasswordHash, request.CurrentPassword))
            throw AppErrors.WrongCurrentPassword();
        ValidateNewPassword(request.NewPassword);
        if (request.NewPassword == request.CurrentPassword)
            throw AppErrors.Validation("A nova senha deve ser diferente da atual.");

        await unitOfWork.InTransactionAsync(() => SetPasswordAsync(user, request.NewPassword!, sessionId, ct), ct);
    }

    private async Task SetPasswordAsync(User user, string password, Guid? keepSessionId, CancellationToken ct)
    {
        user.ChangePasswordHash(passwordHasher.Hash(password));
        await refreshTokens.RevokeAllAsync(user.Id, keepSessionId, Now, ct);
        await resetTokens.DeleteAllAsync(user.Id, ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private TokensResponse IssueTokens(Guid userId, Guid sessionId)
    {
        var access = tokens.CreateAccessToken(userId, sessionId);
        var refresh = tokens.CreateOpaqueToken();
        refreshTokens.Add(new RefreshToken(userId, sessionId, tokens.HashToken(refresh), Now + tokens.RefreshTokenLifetime));
        return new TokensResponse(access.Value, refresh, access.ExpiresAt);
    }

    private async Task<RefreshToken?> FindRefreshTokenAsync(string? token, CancellationToken ct) =>
        string.IsNullOrEmpty(token) ? null : await refreshTokens.GetByHashAsync(tokens.HashToken(token), ct);

    private async Task<User> GetUserAsync(Guid userId, CancellationToken ct) =>
        await users.GetByIdAsync(userId, ct) ?? throw AppErrors.Unauthorized();

    private static void ValidateNewPassword(string? password)
    {
        if (password is null || password.Length < MinimumPasswordLength)
            throw AppErrors.Validation($"A nova senha deve ter pelo menos {MinimumPasswordLength} caracteres.");
        if (password.Length > MaximumPasswordLength)
            throw AppErrors.Validation($"A nova senha deve ter no máximo {MaximumPasswordLength} caracteres.");
    }
}
