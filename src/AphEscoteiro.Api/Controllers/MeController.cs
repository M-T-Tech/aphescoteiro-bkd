using AphEscoteiro.Api.Errors;
using AphEscoteiro.Application.Auth;
using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Controllers;

[Route("api/me")]
public class MeController(AuthService auth) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserResponse>> GetProfile(CancellationToken ct) =>
        Ok(await auth.GetProfileAsync(CurrentUserId, ct));

    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesError(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        await auth.ChangePasswordAsync(CurrentUserId, CurrentSessionId, request, ct);
        return NoContent();
    }
}
