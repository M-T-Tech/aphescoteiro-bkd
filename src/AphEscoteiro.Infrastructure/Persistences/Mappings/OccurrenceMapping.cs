using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AphEscoteiro.Infrastructure.Persistences.Mappings;

public class OccurrenceMapping : IEntityTypeConfiguration<Occurrence>
{
    public void Configure(EntityTypeBuilder<Occurrence> builder)
    {
        builder.ToTable("occurrences");
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.CreatedBy).HasMaxLength(100);
        builder.Property(o => o.RequestHash).HasMaxLength(64);
        builder.Property(o => o.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(o => o.ReferralType).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(o => new { o.RegisteredById, o.IdempotencyKey }).IsUnique();
        builder.HasIndex(o => new { o.RegisteredById, o.OccurredAt });

        // Restrict: excluir um jovem, uma atividade ou um profissional nunca apaga registros clínicos.
        builder.HasOne(o => o.Participant).WithMany().HasForeignKey(o => o.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Activity).WithMany().HasForeignKey(o => o.ActivityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.RegisteredBy).WithMany().HasForeignKey(o => o.RegisteredById).OnDelete(DeleteBehavior.Restrict);

        builder.OwnsMany(o => o.VitalSigns, vitals =>
        {
            vitals.ToTable("occurrence_vital_signs");
            vitals.WithOwner().HasForeignKey("OccurrenceId");
            vitals.Property<int>("Id");
            vitals.HasKey("OccurrenceId", "Id");
        });
    }
}
