using AphEscoteiro.Application.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Controllers;

[Route("api/me/dashboard")]
public class DashboardController(DashboardService dashboard) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<DashboardResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardResponse>> Get(CancellationToken ct) =>
        Ok(await dashboard.GetAsync(CurrentUserId, ct));
}
