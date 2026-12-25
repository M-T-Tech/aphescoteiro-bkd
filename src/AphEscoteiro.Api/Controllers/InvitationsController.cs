using AphEscoteiro.Api.Errors;
using AphEscoteiro.Application.Activities;
using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Controllers;

[Route("api")]
public class InvitationsController(ActivityService activities) : ApiControllerBase
{
    [HttpGet("me/invitations")]
    [ProducesResponseType<IReadOnlyList<InvitationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InvitationResponse>>> ListMine(CancellationToken ct) =>
        Ok(await activities.ListInvitationsAsync(CurrentUserId, ct));

    [HttpPost("invitations/{id:guid}/accept")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesError(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Accept(Guid id, CancellationToken ct)
    {
        await activities.AcceptInvitationAsync(id, CurrentUserId, ct);
        return NoContent();
    }

    [HttpPost("invitations/{id:guid}/decline")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesError(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Decline(Guid id, CancellationToken ct)
    {
        await activities.DeclineInvitationAsync(id, CurrentUserId, ct);
        return NoContent();
    }
}
