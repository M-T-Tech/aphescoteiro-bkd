using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AphEscoteiro.Infrastructure.Persistences.Mappings;

public class ActivityEnrollmentMapping : IEntityTypeConfiguration<ActivityEnrollment>
{
    public void Configure(EntityTypeBuilder<ActivityEnrollment> builder)
    {
        builder.ToTable("activity_enrollments");
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.CreatedBy).HasMaxLength(100);
        builder.HasIndex(e => new { e.ActivityId, e.ParticipantId }).IsUnique();
        builder.HasOne<Activity>().WithMany().HasForeignKey(e => e.ActivityId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Participant>().WithMany().HasForeignKey(e => e.ParticipantId).OnDelete(DeleteBehavior.Cascade);
    }
}
