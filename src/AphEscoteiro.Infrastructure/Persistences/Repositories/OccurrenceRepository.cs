using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Domain.Entities;
using AphEscoteiro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AphEscoteiro.Infrastructure.Persistences.Repositories;

public class OccurrenceRepository(AppDbContext db) : IOccurrenceRepository
{
    public void Add(Occurrence occurrence) => db.Occurrences.Add(occurrence);

    public Task<Occurrence?> GetByKeyAsync(Guid userId, Guid idempotencyKey, CancellationToken ct) =>
        Complete().FirstOrDefaultAsync(o => o.RegisteredById == userId && o.IdempotencyKey == idempotencyKey, ct);

    public Task<Occurrence?> GetVisibleAsync(Guid userId, Guid occurrenceId, DateTime now, CancellationToken ct) =>
        VisibleTo(userId, now).FirstOrDefaultAsync(o => o.Id == occurrenceId, ct);

    public Task<List<Occurrence>> ListVisibleByParticipantAsync(Guid userId, string registrationNumber, DateTime now, CancellationToken ct) =>
        VisibleTo(userId, now).Where(o => o.Participant.RegistrationNumber == registrationNumber)
            .OrderByDescending(o => o.OccurredAt).ThenBy(o => o.Id).ToListAsync(ct);

    public Task<List<Occurrence>> ListRegisteredByAsync(Guid userId, int? limit, CancellationToken ct)
    {
        IQueryable<Occurrence> query = Complete().Where(o => o.RegisteredById == userId)
            .OrderByDescending(o => o.OccurredAt).ThenBy(o => o.Id);
        return (limit is { } count ? query.Take(count) : query).ToListAsync(ct);
    }

    public Task<int> CountRegisteredByAsync(Guid userId, CancellationToken ct) =>
        db.Occurrences.CountAsync(o => o.RegisteredById == userId, ct);

    private IQueryable<Occurrence> Complete() => db.Occurrences.AsNoTracking()
        .Include(o => o.Participant).Include(o => o.Activity).Include(o => o.RegisteredBy);

    private IQueryable<Occurrence> VisibleTo(Guid userId, DateTime now)
    {
        var team = db.ActivityMemberships.Where(m => m.UserId == userId && m.Status == MembershipStatus.Approved);
        return Complete().Where(o =>
            o.RegisteredById == userId
            || team.Any(m => m.ActivityId == o.ActivityId)
            || db.ActivityEnrollments.Any(e => e.ParticipantId == o.ParticipantId
                && team.Any(m => m.ActivityId == e.ActivityId && m.Activity.EndsAt > now)));
    }
}
