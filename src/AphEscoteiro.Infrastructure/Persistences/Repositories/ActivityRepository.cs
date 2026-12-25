using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Activities;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AphEscoteiro.Infrastructure.Persistences.Repositories;

public class ActivityRepository(AppDbContext db) : IActivityRepository
{
    public Task<List<ActivityView>> ListAsync(Guid userId, ActivityScope scope, DateTime now, CancellationToken ct)
    {
        var mine = db.ActivityMemberships.Where(m => m.UserId == userId);
        var query = scope == ActivityScope.Mine
            ? db.Activities.Where(a => mine.Any(m => m.ActivityId == a.Id
                && (m.Status == MembershipStatus.Approved || m.Status == MembershipStatus.Requested)))
            : db.Activities.Where(a => a.EndsAt > now
                && !mine.Any(m => m.ActivityId == a.Id && m.Status == MembershipStatus.Approved));
        return ToViews(query.OrderBy(a => a.StartsAt).ThenBy(a => a.Id), userId).ToListAsync(ct);
    }

    public Task<ActivityView?> GetViewAsync(Guid activityId, Guid userId, CancellationToken ct) =>
        ToViews(db.Activities.Where(a => a.Id == activityId), userId).FirstOrDefaultAsync(ct);

    public Task<List<ActivityMembership>> ListTeamAsync(Guid activityId, CancellationToken ct) =>
        db.ActivityMemberships.AsNoTracking().Include(m => m.User)
            .Where(m => m.ActivityId == activityId && m.Status == MembershipStatus.Approved)
            .OrderBy(m => m.User.Name).ToListAsync(ct);

    public Task<List<ActivityMembership>> ListInvitationsAsync(Guid userId, DateTime now, CancellationToken ct) =>
        db.ActivityMemberships.AsNoTracking().Include(m => m.Activity)
            .Where(m => m.UserId == userId && m.Status == MembershipStatus.Invited && m.Activity.EndsAt > now)
            .OrderBy(m => m.Activity.StartsAt).ToListAsync(ct);

    public Task<ActivityMembership?> GetInvitationAsync(Guid invitationId, Guid userId, CancellationToken ct) =>
        db.ActivityMemberships.Include(m => m.Activity)
            .FirstOrDefaultAsync(m => m.Id == invitationId && m.UserId == userId && m.InvitedBy != null, ct);

    public void AddMembership(ActivityMembership membership) => db.ActivityMemberships.Add(membership);

    private IQueryable<ActivityView> ToViews(IQueryable<Activity> query, Guid userId) =>
        query.AsNoTracking().Select(a => new ActivityView(
            a,
            db.ActivityMemberships.Count(m => m.ActivityId == a.Id && m.Status == MembershipStatus.Approved),
            db.ActivityEnrollments.Count(e => e.ActivityId == a.Id),
            db.ActivityMemberships.FirstOrDefault(m => m.ActivityId == a.Id && m.UserId == userId)));
}
