using AphEscoteiro.Api.Errors;
using AphEscoteiro.Application.Occurrences;
using Microsoft.AspNetCore.Mvc;

namespace AphEscoteiro.Api.Controllers;

[Route("api")]
public class OccurrencesController(OccurrenceService occurrences) : ApiControllerBase
{
    /// <summary>Atendimentos registrados pelo próprio profissional (o app envia mine=true, único modo existente).</summary>
    [HttpGet("occurrences")]
    [ProducesResponseType<IReadOnlyList<OccurrenceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OccurrenceResponse>>> ListMine(CancellationToken ct) =>
        Ok(await occurrences.ListMineAsync(CurrentUserId, ct));

    [HttpGet("occurrences/{id:guid}")]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesResponseType<OccurrenceResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OccurrenceResponse>> Get(Guid id, CancellationToken ct) =>
        Ok(await occurrences.GetAsync(CurrentUserId, id, ct));

    /// <summary>Registra um atendimento. Reenviar com a mesma Idempotency-Key não duplica o registro.</summary>
    [HttpPost("occurrences")]
    [ProducesError(StatusCodes.Status403Forbidden)]
    [ProducesError(StatusCodes.Status404NotFound)]
    [ProducesError(StatusCodes.Status409Conflict)]
    [ProducesError(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<OccurrenceResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<OccurrenceResponse>> Create(
        [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey, CreateOccurrenceRequest request, CancellationToken ct)
    {
        var occurrence = await occurrences.CreateAsync(CurrentUserId, idempotencyKey, request, ct);
        return CreatedAtAction(nameof(Get), new { id = occurrence.Id }, occurrence);
    }

    [HttpGet("participants/{registrationNumber:maxlength(20)}/occurrences")]
    [ProducesError(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<IReadOnlyList<OccurrenceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OccurrenceResponse>>> ListByParticipant(string registrationNumber, CancellationToken ct) =>
        Ok(await occurrences.ListByParticipantAsync(CurrentUserId, registrationNumber, ct));
}
