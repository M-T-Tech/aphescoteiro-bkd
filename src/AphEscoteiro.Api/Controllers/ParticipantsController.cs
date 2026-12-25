using AphEscoteiro.Api.Errors;
using AphEscoteiro.Application.Participants;
using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Controllers;

[Route("api")]
public class ParticipantsController(ParticipantService participants) : ApiControllerBase
{
    /// <summary>Busca por nome ou número de registro, entre os jovens das atividades do profissional.</summary>
    [HttpGet("participants")]
    [ProducesError(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<IReadOnlyList<ParticipantResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ParticipantResponse>>> Search([FromQuery] string? query, CancellationToken ct) =>
        Ok(await participants.SearchAsync(CurrentUserId, query, ct));

    [HttpGet("participants/{registrationNumber:maxlength(20)}")]
    [ProducesError(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ParticipantResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ParticipantResponse>> Get(string registrationNumber, CancellationToken ct) =>
        Ok(await participants.GetAsync(CurrentUserId, registrationNumber, ct));

    [HttpGet("participants/{registrationNumber:maxlength(20)}/medical-record")]
    [ProducesError(StatusCodes.Status403Forbidden)]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesResponseType<MedicalRecordResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MedicalRecordResponse>> GetMedicalRecord(string registrationNumber, CancellationToken ct) =>
        Ok(await participants.GetMedicalRecordAsync(CurrentUserId, registrationNumber, ct));

    [HttpGet("activities/{activityId:guid}/participants")]
    [ProducesError(StatusCodes.Status403Forbidden)]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesResponseType<IReadOnlyList<ParticipantResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ParticipantResponse>>> ListByActivity(Guid activityId, CancellationToken ct) =>
        Ok(await participants.ListByActivityAsync(CurrentUserId, activityId, ct));
}
