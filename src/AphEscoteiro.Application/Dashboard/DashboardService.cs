using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Activities;
using AphEscoteiro.Application.Occurrences;
using AphEscoteiro.Domain.Enums;

namespace AphEscoteiro.Application.Dashboard;

public record DashboardResponse(
    int TotalOccurrences, int LinkedActivities, int PendingItems, ActivityResponse? CurrentActivity,
    IReadOnlyList<OccurrenceResponse> RecentOccurrences);

/// <summary>Resumo da tela inicial do app.</summary>
public class DashboardService(ActivityService activities, IOccurrenceRepository occurrences)
{
    private const int RecentCount = 3;

    public async Task<DashboardResponse> GetAsync(Guid userId, CancellationToken ct)
    {
        var open = (await activities.ListAsync(userId, ActivityScope.Mine, ct)).Where(a => a.Status != ActivityStatus.Finished).ToList();
        var approved = open.Where(a => a.MyMembership!.Status == MembershipStatus.Approved).ToList();
        var invitations = await activities.ListInvitationsAsync(userId, ct);

        return new DashboardResponse(
            await occurrences.CountRegisteredByAsync(userId, ct),
            approved.Count,
            invitations.Count + (open.Count - approved.Count), // convites sem resposta + solicitações aguardando aprovação
            approved.FirstOrDefault(a => a.Status == ActivityStatus.InProgress),
            (await occurrences.ListRegisteredByAsync(userId, RecentCount, ct)).ConvertAll(OccurrenceResponse.From));
    }
}
