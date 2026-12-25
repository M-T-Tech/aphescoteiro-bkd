using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Application.Auth;

// Espelham os modelos do app iOS (Core/Models/Domain.swift e AuthWorker.swift).

public record LoginRequest(string? Email, string? Password);
public record RefreshTokenRequest(string? RefreshToken);
public record ForgotPasswordRequest(string? Email);
public record ResetPasswordRequest(string? Token, string? NewPassword);
public record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

public record UserResponse(Guid Id, string Name, string Email, string? Phone, string? ScoutGroup, AphStatus AphStatus)
{
    public static UserResponse From(User user) =>
        new(user.Id, user.Name, user.Email, user.Phone, user.ScoutGroup, user.AphStatus);
}

public record TokensResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt);
public record LoginResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt, UserResponse User);
