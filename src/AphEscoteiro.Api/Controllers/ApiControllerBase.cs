using System.Security.Claims;
using AphEscoteiro.Api.Errors;
using AphEscoteiro.Application.Common;
using AphEscoteiro.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] // Dados pessoais: o iOS não deve gravar as respostas em disco.
[ProducesError(StatusCodes.Status400BadRequest)]
[ProducesError(StatusCodes.Status401Unauthorized)]
[ProducesError(StatusCodes.Status500InternalServerError)]
[ProducesError(StatusCodes.Status503ServiceUnavailable)]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid CurrentUserId => GetIdClaim("sub");
    protected Guid CurrentSessionId => GetIdClaim(JwtOptions.SessionClaim);

    private Guid GetIdClaim(string claim) =>
        Guid.TryParse(User.FindFirstValue(claim), out var id) ? id : throw AppErrors.Unauthorized();
}
