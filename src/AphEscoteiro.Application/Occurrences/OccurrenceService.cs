using System.Security.Cryptography;
using System.Text.Json;
using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Common;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Application.Occurrences;

public class OccurrenceService(
    IOccurrenceRepository occurrences,
    IActivityRepository activities,
    IParticipantRepository participants,
    IAccessLogRepository accessLogs,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <summary>Folga para atendimentos na montagem e na desmontagem do acampamento.</summary>
    private static readonly TimeSpan PeriodMargin = TimeSpan.FromDays(1);

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Registra o atendimento uma única vez por chave. O reenvio devolve o registro já feito, mesmo que a
    /// atividade tenha terminado; a mesma chave com conteúdo diferente é recusada, para nada se perder em silêncio.
    /// </summary>
    public async Task<OccurrenceResponse> CreateAsync(Guid userId, Guid? idempotencyKey, CreateOccurrenceRequest request, CancellationToken ct)
    {
        if (idempotencyKey is not { } key) throw AppErrors.Validation("Envie o cabeçalho Idempotency-Key.");
        var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));
        if (await FindPreviousAsync(userId, key, hash, ct) is { } previous) return previous;

        OccurrenceValidator.Validate(request, Now);
        var occurredAt = request.OccurredAt!.Value.ToUniversalTime();
        var activity = await GetTeamActivityAsync(userId, request.ActivityId!.Value, ct);
        if (occurredAt < activity.StartsAt - PeriodMargin || occurredAt > activity.EndsAt + PeriodMargin)
            throw AppErrors.OutsideActivityPeriod();
        var participant = await participants.GetEnrolledAsync(activity.Id, request.ParticipantRegistrationNumber!.Trim(), ct)
            ?? throw AppErrors.ParticipantNotEnrolled();

        var occurrence = new Occurrence
        {
            ParticipantId = participant.Id,
            ActivityId = activity.Id,
            RegisteredById = userId,
            IdempotencyKey = key,
            RequestHash = hash,
            OccurredAt = occurredAt,
            Type = request.Type!.Value,
            ChiefComplaint = request.ChiefComplaint!.Trim(),
            InitialDescription = request.InitialDescription?.Trim() ?? "",
            Procedures = [.. (request.Procedures ?? []).Select(Clean).OfType<string>()],
            Interventions = Clean(request.Interventions),
            ReferralType = request.Referral!.Type!.Value,
            ReferralDestination = Clean(request.Referral.Destination),
            ReferralNotes = Clean(request.Referral.Notes),
            FinalNotes = Clean(request.FinalNotes),
            VitalSigns = [.. (request.VitalSigns ?? []).Select(v => new VitalSigns
            {
                MeasuredAt = v!.MeasuredAt!.Value.ToUniversalTime(),
                HeartRate = v.HeartRate,
                RespiratoryRate = v.RespiratoryRate,
                SystolicPressure = v.SystolicPressure,
                DiastolicPressure = v.DiastolicPressure,
                Temperature = v.Temperature,
                OxygenSaturation = v.OxygenSaturation,
                BloodGlucose = v.BloodGlucose
            })]
        };
        occurrences.Add(occurrence);
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (AppException e) when (e.Code == AppErrors.ConcurrentChangeCode)
        {
            // Outra tentativa do mesmo envio chegou ao mesmo tempo e gravou primeiro.
        }
        return await FindPreviousAsync(userId, key, hash, ct) ?? throw AppErrors.ConcurrentChange();
    }

    /// <summary>Sem auditoria: são os atendimentos que o próprio profissional registrou.</summary>
    public async Task<IReadOnlyList<OccurrenceResponse>> ListMineAsync(Guid userId, CancellationToken ct) =>
        (await occurrences.ListRegisteredByAsync(userId, limit: null, ct)).ConvertAll(OccurrenceResponse.From);

    public async Task<OccurrenceResponse> GetAsync(Guid userId, Guid occurrenceId, CancellationToken ct)
    {
        var occurrence = await occurrences.GetVisibleAsync(userId, occurrenceId, Now, ct);
        accessLogs.Add(new AccessLog(userId, AccessAction.Occurrence, occurrence is not null,
            occurrence?.Participant.RegistrationNumber, occurrence?.ActivityId, occurrenceId));
        await unitOfWork.SaveChangesAsync(ct);
        return OccurrenceResponse.From(occurrence ?? throw AppErrors.OccurrenceNotFound());
    }

    public async Task<IReadOnlyList<OccurrenceResponse>> ListByParticipantAsync(Guid userId, string registrationNumber, CancellationToken ct)
    {
        var granted = await participants.GetAsync(userId, registrationNumber, ct) is not null;
        accessLogs.Add(new AccessLog(userId, AccessAction.ParticipantOccurrences, granted, registrationNumber));
        await unitOfWork.SaveChangesAsync(ct);
        if (!granted) throw AppErrors.ParticipantNotAllowed();

        return (await occurrences.ListVisibleByParticipantAsync(userId, registrationNumber, Now, ct)).ConvertAll(OccurrenceResponse.From);
    }

    private async Task<OccurrenceResponse?> FindPreviousAsync(Guid userId, Guid key, string hash, CancellationToken ct)
    {
        var previous = await occurrences.GetByKeyAsync(userId, key, ct);
        if (previous is null) return null;
        return previous.RequestHash == hash ? OccurrenceResponse.From(previous) : throw AppErrors.OccurrenceAlreadyRegistered();
    }

    private async Task<Activity> GetTeamActivityAsync(Guid userId, Guid activityId, CancellationToken ct)
    {
        var view = await activities.GetViewAsync(activityId, userId, ct) ?? throw AppErrors.ActivityNotFound();
        return view.Membership?.Status == MembershipStatus.Approved ? view.Activity : throw AppErrors.CannotRegisterOccurrence();
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
