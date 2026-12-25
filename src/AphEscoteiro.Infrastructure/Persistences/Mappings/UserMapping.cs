using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AphEscoteiro.Infrastructure.Persistences.Mappings;

public class UserMapping : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.Property(u => u.Id).ValueGeneratedNever();
        builder.Property(u => u.CreatedBy).HasMaxLength(100);
        builder.Property(u => u.Name).HasMaxLength(200);
        builder.Property(u => u.Email).HasMaxLength(254);
        builder.Property(u => u.Phone).HasMaxLength(30);
        builder.Property(u => u.ScoutGroup).HasMaxLength(200);
        builder.Property(u => u.Profession).HasMaxLength(100);
        builder.Property(u => u.AphStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(u => u.PasswordHash).HasMaxLength(500);
        builder.HasIndex(u => u.Email).IsUnique();
    }
}
