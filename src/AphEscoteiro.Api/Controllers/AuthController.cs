using AphEscoteiro.Api.Errors;
using AphEscoteiro.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AphEscoteiro.Api.Controllers;

[Route("api/auth")]
[AllowAnonymous]
public class AuthController(AuthService auth) : ApiControllerBase
{
    public const string RateLimitPolicy = "auth";

    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesError(StatusCodes.Status422UnprocessableEntity)]
    [ProducesError(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Ok(await auth.LoginAsync(request, ct));

    [HttpPost("refresh")]
    [ProducesResponseType<TokensResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TokensResponse>> Refresh(RefreshTokenRequest request, CancellationToken ct) =>
        Ok(await auth.RefreshAsync(request, ct));

    /// <summary>Anônimo de propósito: o refresh token identifica a sessão mesmo com o acesso expirado.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken ct)
    {
        await auth.LogoutAsync(request, ct);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesError(StatusCodes.Status422UnprocessableEntity)]
    [ProducesError(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        await auth.RequestPasswordResetAsync(request, ct);
        return NoContent();
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesError(StatusCodes.Status422UnprocessableEntity)]
    [ProducesError(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        await auth.ResetPasswordAsync(request, ct);
        return NoContent();
    }
}
