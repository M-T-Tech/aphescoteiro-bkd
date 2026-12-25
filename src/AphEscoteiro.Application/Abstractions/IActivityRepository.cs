using AphEscoteiro.Application.Activities;
using AphEscoteiro.Domain.Entities;

namespace AphEscoteiro.Application.Abstractions;

/// <summary>Atividade com o tamanho da equipe aprovada, o número de jovens inscritos e o vínculo do profissional que consulta.</summary>
public record ActivityView(Activity Activity, int TeamCount, int ParticipantsCount, ActivityMembership? Membership);

public interface IActivityRepository
{
    Task<List<ActivityView>> ListAsync(Guid userId, ActivityScope scope, DateTime now, CancellationToken ct);
    Task<ActivityView?> GetViewAsync(Guid activityId, Guid userId, CancellationToken ct);

    /// <summary>Equipe aprovada, com os dados do profissional.</summary>
    Task<List<ActivityMembership>> ListTeamAsync(Guid activityId, CancellationToken ct);

    /// <summary>Convites sem resposta de atividades não concluídas, com a atividade.</summary>
    Task<List<ActivityMembership>> ListInvitationsAsync(Guid userId, DateTime now, CancellationToken ct);

    /// <summary>Convite do próprio profissional, já respondido ou não, com a atividade.</summary>
    Task<ActivityMembership?> GetInvitationAsync(Guid invitationId, Guid userId, CancellationToken ct);

    void AddMembership(ActivityMembership membership);
}
