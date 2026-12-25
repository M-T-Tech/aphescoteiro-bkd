using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AphEscoteiro.Infrastructure.Persistences.Mappings;

public class ActivityMembershipMapping : IEntityTypeConfiguration<ActivityMembership>
{
    public void Configure(EntityTypeBuilder<ActivityMembership> builder)
    {
        builder.ToTable("activity_memberships");
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.CreatedBy).HasMaxLength(100);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Role).HasMaxLength(100);
        builder.Property(m => m.InvitedBy).HasMaxLength(200);
        builder.HasIndex(m => new { m.ActivityId, m.UserId }).IsUnique();
        builder.HasOne(m => m.Activity).WithMany().HasForeignKey(m => m.ActivityId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
