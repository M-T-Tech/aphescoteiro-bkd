using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AphEscoteiro.Infrastructure.Persistences.Mappings;

public class ParticipantMapping : IEntityTypeConfiguration<Participant>
{
    public void Configure(EntityTypeBuilder<Participant> builder)
    {
        builder.ToTable("participants");
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.CreatedBy).HasMaxLength(100);
        builder.Property(p => p.RegistrationNumber).HasMaxLength(20);
        builder.Property(p => p.Name).HasMaxLength(200);
        builder.Property(p => p.SearchName).HasMaxLength(200);
        builder.Property(p => p.ScoutGroup).HasMaxLength(200);
        builder.Property(p => p.Branch).HasMaxLength(50);
        builder.Property(p => p.AlertsSummary).HasMaxLength(500);
        builder.HasIndex(p => p.RegistrationNumber).IsUnique();
    }
}
