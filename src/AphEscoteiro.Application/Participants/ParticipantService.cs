using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Common;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace AphEscoteiro.Application.Participants;

/// <summary>
/// Consulta de dados de jovens. Todo acesso é gravado na auditoria antes de os dados saírem daqui;
/// se a gravação falhar, a consulta falha junto.
/// </summary>
public class ParticipantService(
    IParticipantRepository participants,
    IActivityRepository activities,
    IAccessLogRepository accessLogs,
    IPaxtuClient paxtu,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<ParticipantService> logger)
{
    public const int MinimumQueryLength = 3;
    public const int MaximumQueryLength = 100;
    public const int MaximumResults = 50;

    public async Task<IReadOnlyList<ParticipantResponse>> SearchAsync(Guid userId, string? query, CancellationToken ct)
    {
        query = query?.Trim() ?? "";
        if (query.Length < MinimumQueryLength) throw AppErrors.Validation($"Digite pelo menos {MinimumQueryLength} caracteres.");
        if (query.Length > MaximumQueryLength) throw AppErrors.Validation($"A busca aceita no máximo {MaximumQueryLength} caracteres.");

        // O registro pode vir como no crachá, com hífen ("123456-7").
        var digits = query.Replace("-", "");
        var registrationNumber = digits.Length > 0 && digits.All(char.IsAsciiDigit) ? digits : null;
        var terms = Participant.Normalize(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var found = await participants.SearchAsync(userId, terms, registrationNumber, MaximumResults, ct);
        foreach (var participant in found)
            accessLogs.Add(new AccessLog(userId, AccessAction.Search, granted: true, participant.RegistrationNumber));
        await unitOfWork.SaveChangesAsync(ct);
        return found.ConvertAll(ParticipantResponse.From);
    }

    public async Task<IReadOnlyList<ParticipantResponse>> ListByActivityAsync(Guid userId, Guid activityId, CancellationToken ct)
    {
        var view = await activities.GetViewAsync(activityId, userId, ct) ?? throw AppErrors.ActivityNotFound();
        var granted = view.Membership?.Status == MembershipStatus.Approved;
        await LogAsync(new AccessLog(userId, AccessAction.ActivityParticipants, granted, activityId: activityId), ct);
        if (!granted) throw AppErrors.NotInTeam();

        return (await participants.ListByActivityAsync(activityId, ct)).ConvertAll(ParticipantResponse.From);
    }

    public async Task<ParticipantResponse> GetAsync(Guid userId, string registrationNumber, CancellationToken ct)
    {
        var participant = await participants.GetAsync(userId, registrationNumber, ct);
        await LogAsync(new AccessLog(userId, AccessAction.Profile, participant is not null, registrationNumber), ct);
        return ParticipantResponse.From(participant ?? throw AppErrors.ParticipantNotAllowed());
    }

    /// <summary>A ficha é mais restrita que o perfil: só enquanto houver atividade em comum não concluída.</summary>
    public async Task<MedicalRecordResponse> GetMedicalRecordAsync(Guid userId, string registrationNumber, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var granted = await participants.IsInOpenActivityAsync(userId, registrationNumber, now, ct);
        await LogAsync(new AccessLog(userId, AccessAction.MedicalRecord, granted, registrationNumber), ct);
        if (!granted)
            throw await participants.GetAsync(userId, registrationNumber, ct) is null
                ? AppErrors.ParticipantNotAllowed()
                : AppErrors.MedicalRecordClosed();

        try
        {
            return await paxtu.GetMedicalRecordAsync(registrationNumber, ct) ?? throw AppErrors.MedicalRecordUnavailable();
        }
        catch (PaxtuUnavailableException e)
        {
            logger.LogWarning(e, "PAXTU indisponível ao consultar ficha médica");
            throw AppErrors.PaxtuUnavailable();
        }
    }

    private async Task LogAsync(AccessLog log, CancellationToken ct)
    {
        accessLogs.Add(log);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
