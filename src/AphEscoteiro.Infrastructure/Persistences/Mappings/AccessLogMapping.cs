using AphEscoteiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AphEscoteiro.Infrastructure.Persistences.Mappings;

public class AccessLogMapping : IEntityTypeConfiguration<AccessLog>
{
    public void Configure(EntityTypeBuilder<AccessLog> builder)
    {
        builder.ToTable("access_logs");
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.CreatedBy).HasMaxLength(100);
        builder.Property(l => l.Action).HasConversion<string>().HasMaxLength(30);
        builder.Property(l => l.RegistrationNumber).HasMaxLength(20);
        builder.HasIndex(l => new { l.RegistrationNumber, l.CreatedAt });
        builder.HasIndex(l => new { l.UserId, l.CreatedAt });
    }
}
