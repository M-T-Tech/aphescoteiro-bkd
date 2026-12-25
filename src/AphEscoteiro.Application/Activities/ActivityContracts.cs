using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Application.Activities;

// Espelham os modelos do app iOS (Core/Models/Domain.swift).

public enum ActivityScope
{
    /// <summary>Atividades em que o profissional está aprovado ou aguarda aprovação.</summary>
    Mine,

    /// <summary>Atividades não concluídas em que ele ainda não faz parte da equipe.</summary>
    Available
}

public record MembershipResponse(MembershipStatus Status, string? Role, IReadOnlyList<string> Permissions, Guid? InvitationId);

public record ActivityResponse(
    Guid Id, string Name, string Description, string Location, DateTime StartsAt, DateTime EndsAt, ActivityStatus Status,
    IReadOnlyList<string> Coordinators, int AphTeamCount, int ParticipantsCount, MembershipResponse? MyMembership);

public record ActivityMemberResponse(Guid Id, string Name, string Role, string? Profession);

public record InvitationResponse(
    Guid Id, Guid ActivityId, string ActivityName, string InvitedBy, DateTime SentAt, DateTime StartsAt, string? Role);
