using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Common;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Application.Activities;

public class ActivityService(IActivityRepository activities, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public const string DefaultRole = "Equipe de APH";

    private static readonly string[] TeamPermissions = ["participants.read", "medical_record.read", "occurrences.write"];

    /// <summary>Depois da atividade a ficha médica fecha; o registro de um atendimento atrasado continua possível.</summary>
    private static readonly string[] FinishedPermissions = ["participants.read", "occurrences.write"];

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<ActivityResponse>> ListAsync(Guid userId, ActivityScope scope, CancellationToken ct)
    {
        var now = Now;
        return (await activities.ListAsync(userId, scope, now, ct)).ConvertAll(view => ToResponse(view, now));
    }

    public async Task<ActivityResponse> GetAsync(Guid activityId, Guid userId, CancellationToken ct) =>
        ToResponse(await GetViewAsync(activityId, userId, ct), Now);

    public async Task<IReadOnlyList<ActivityMemberResponse>> ListTeamAsync(Guid activityId, Guid userId, CancellationToken ct)
    {
        await GetViewAsync(activityId, userId, ct);
        return (await activities.ListTeamAsync(activityId, ct))
            .ConvertAll(m => new ActivityMemberResponse(m.UserId, m.User.Name, m.Role ?? DefaultRole, m.User.Profession));
    }

    public async Task<IReadOnlyList<InvitationResponse>> ListInvitationsAsync(Guid userId, CancellationToken ct) =>
        (await activities.ListInvitationsAsync(userId, Now, ct)).ConvertAll(m => new InvitationResponse(
            m.Id, m.ActivityId, m.Activity.Name, m.InvitedBy!, m.CreatedAt, m.Activity.StartsAt, m.Role));

    /// <summary>Repetir uma solicitação pendente não é erro: o app pode reenviar após falha de rede.</summary>
    public async Task RequestParticipationAsync(Guid activityId, Guid userId, CancellationToken ct)
    {
        var view = await GetViewAsync(activityId, userId, ct);
        switch (view.Membership?.Status)
        {
            case MembershipStatus.Requested: return;
            case MembershipStatus.Approved: throw AppErrors.AlreadyMember();
            case MembershipStatus.Invited: throw AppErrors.InvitationPending();
            case MembershipStatus.Rejected: throw AppErrors.RequestRejected();
            case MembershipStatus.Declined: throw AppErrors.InvitationDeclined();
        }
        EnsureNotFinished(view.Activity);

        activities.AddMembership(ActivityMembership.Request(activityId, userId));
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task AcceptInvitationAsync(Guid invitationId, Guid userId, CancellationToken ct)
    {
        var invitation = await GetInvitationAsync(invitationId, userId, ct);
        if (invitation.Status == MembershipStatus.Approved) return;
        if (invitation.Status != MembershipStatus.Invited) throw AppErrors.InvitationDeclined();
        EnsureNotFinished(invitation.Activity);

        invitation.Accept();
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeclineInvitationAsync(Guid invitationId, Guid userId, CancellationToken ct)
    {
        var invitation = await GetInvitationAsync(invitationId, userId, ct);
        if (invitation.Status == MembershipStatus.Declined) return;
        if (invitation.Status != MembershipStatus.Invited) throw AppErrors.InvitationAccepted();

        invitation.Decline();
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<ActivityView> GetViewAsync(Guid activityId, Guid userId, CancellationToken ct) =>
        await activities.GetViewAsync(activityId, userId, ct) ?? throw AppErrors.ActivityNotFound();

    /// <summary>Convite de outra pessoa responde "não encontrado", sem revelar que existe.</summary>
    private async Task<ActivityMembership> GetInvitationAsync(Guid invitationId, Guid userId, CancellationToken ct) =>
        await activities.GetInvitationAsync(invitationId, userId, ct) ?? throw AppErrors.InvitationNotFound();

    private void EnsureNotFinished(Activity activity)
    {
        if (activity.IsFinished(Now)) throw AppErrors.ActivityFinished();
    }

    private static ActivityResponse ToResponse(ActivityView view, DateTime now)
    {
        var (activity, teamCount, participantsCount, membership) = view;
        return new ActivityResponse(
            activity.Id, activity.Name, activity.Description, activity.Location, activity.StartsAt, activity.EndsAt,
            Activity.StatusAt(activity.StartsAt, activity.EndsAt, now), activity.Coordinators, teamCount, participantsCount,
            membership is null ? null : new MembershipResponse(
                membership.Status, membership.Role,
                membership.Status != MembershipStatus.Approved ? []
                    : activity.IsFinished(now) ? FinishedPermissions : TeamPermissions,
                membership.Status == MembershipStatus.Invited ? membership.Id : null));
    }
}
