using AphEscoteiro.Api.Errors;
using AphEscoteiro.Application.Activities;
using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Controllers;

[Route("api/activities")]
public class ActivitiesController(ActivityService activities) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ActivityResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ActivityResponse>>> List([FromQuery] ActivityScope scope, CancellationToken ct) =>
        Ok(await activities.ListAsync(CurrentUserId, scope, ct));

    [HttpGet("{id:guid}")]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ActivityResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ActivityResponse>> Get(Guid id, CancellationToken ct) =>
        Ok(await activities.GetAsync(id, CurrentUserId, ct));

    [HttpGet("{id:guid}/members")]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesResponseType<IReadOnlyList<ActivityMemberResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ActivityMemberResponse>>> ListTeam(Guid id, CancellationToken ct) =>
        Ok(await activities.ListTeamAsync(id, CurrentUserId, ct));

    [HttpPost("{id:guid}/requests")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesError(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestParticipation(Guid id, CancellationToken ct)
    {
        await activities.RequestParticipationAsync(id, CurrentUserId, ct);
        return NoContent();
    }
}
