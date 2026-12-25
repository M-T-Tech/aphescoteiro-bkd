using AphEscoteiro.Application.Abstractions;
using AphEscoteiro.Application.Common;
using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AphEscoteiro.Infrastructure.Persistences;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<ActivityMembership> ActivityMemberships => Set<ActivityMembership>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<ActivityEnrollment> ActivityEnrollments => Set<ActivityEnrollment>();
    public DbSet<Occurrence> Occurrences => Set<Occurrence>();
    public DbSet<AccessLog> AccessLogs => Set<AccessLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    async Task IUnitOfWork.SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Duas chamadas simultâneas criando o mesmo registro.
            throw AppErrors.ConcurrentChange();
        }
    }

    async Task IUnitOfWork.InTransactionAsync(Func<Task> action, CancellationToken ct)
    {
        await using var transaction = await Database.BeginTransactionAsync(ct);
        await action();
        await transaction.CommitAsync(ct);
    }
}
