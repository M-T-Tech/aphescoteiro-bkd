using AphEscoteiro.Domain.Entities.Abstractions;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Domain.Entities;

/// <summary>Vínculo único entre um profissional e uma atividade. O Id também identifica o convite.</summary>
public class ActivityMembership : BaseEntity
{
    public Guid ActivityId { get; private set; }
    public Activity Activity { get; private set; } = null!;
    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;
    public MembershipStatus Status { get; private set; }
    public string? Role { get; private set; }

    /// <summary>Nome de quem convidou; nulo quando o vínculo nasceu de uma solicitação.</summary>
    public string? InvitedBy { get; private set; }

    private ActivityMembership() { }

    private ActivityMembership(Guid activityId, Guid userId, MembershipStatus status, string? role, string? invitedBy)
    {
        ActivityId = activityId;
        UserId = userId;
        Status = status;
        Role = role;
        InvitedBy = invitedBy;
    }

    public static ActivityMembership Invite(Guid activityId, Guid userId, string invitedBy, string? role) =>
        new(activityId, userId, MembershipStatus.Invited, role, invitedBy);

    public static ActivityMembership Request(Guid activityId, Guid userId) =>
        new(activityId, userId, MembershipStatus.Requested, null, null);

    public void Accept() => ChangeFrom(MembershipStatus.Invited, MembershipStatus.Approved);
    public void Decline() => ChangeFrom(MembershipStatus.Invited, MembershipStatus.Declined);
    public void Reject() => ChangeFrom(MembershipStatus.Requested, MembershipStatus.Rejected);

    public void Approve(string? role)
    {
        ChangeFrom(MembershipStatus.Requested, MembershipStatus.Approved);
        Role = role;
    }

    private void ChangeFrom(MembershipStatus expected, MembershipStatus next)
    {
        if (Status != expected) throw new InvalidOperationException($"Não é possível passar de {Status} para {next}.");
        Status = next;
    }
}
