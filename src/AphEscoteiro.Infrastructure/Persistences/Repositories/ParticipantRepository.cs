using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AphEscoteiro.Infrastructure.Persistences.Repositories;

public class ParticipantRepository(AppDbContext db) : IParticipantRepository
{
    public Task<List<Participant>> SearchAsync(Guid userId, string[] nameTerms, string? registrationNumber, int limit, CancellationToken ct)
    {
        var query = VisibleTo(userId);
        if (registrationNumber is not null)
            query = query.Where(p => p.RegistrationNumber.Contains(registrationNumber));
        else
            foreach (var term in nameTerms)
                query = query.Where(p => p.SearchName.Contains(term));
        return query.OrderBy(p => p.SearchName).ThenBy(p => p.Id).Take(limit).ToListAsync(ct);
    }

    public Task<Participant?> GetAsync(Guid userId, string registrationNumber, CancellationToken ct) =>
        VisibleTo(userId).FirstOrDefaultAsync(p => p.RegistrationNumber == registrationNumber, ct);

    public Task<bool> IsInOpenActivityAsync(Guid userId, string registrationNumber, DateTime now, CancellationToken ct) =>
        InActivities(TeamActivities(userId).Where(a => a.EndsAt > now)).AnyAsync(p => p.RegistrationNumber == registrationNumber, ct);

    public Task<Participant?> GetEnrolledAsync(Guid activityId, string registrationNumber, CancellationToken ct) =>
        InActivities(db.Activities.Where(a => a.Id == activityId)).FirstOrDefaultAsync(p => p.RegistrationNumber == registrationNumber, ct);

    public Task<List<Participant>> ListByActivityAsync(Guid activityId, CancellationToken ct) =>
        InActivities(db.Activities.Where(a => a.Id == activityId)).OrderBy(p => p.SearchName).ToListAsync(ct);

    private IQueryable<Participant> VisibleTo(Guid userId) => InActivities(TeamActivities(userId));

    private IQueryable<Activity> TeamActivities(Guid userId) => db.Activities.Where(a => db.ActivityMemberships.Any(m =>
        m.ActivityId == a.Id && m.UserId == userId && m.Status == MembershipStatus.Approved));

    private IQueryable<Participant> InActivities(IQueryable<Activity> activities) => db.Participants.AsNoTracking().Where(p =>
        db.ActivityEnrollments.Any(e => e.ParticipantId == p.Id && activities.Any(a => a.Id == e.ActivityId)));
}

public class AccessLogRepository(AppDbContext db) : IAccessLogRepository
{
    public void Add(AccessLog log) => db.AccessLogs.Add(log);
}
