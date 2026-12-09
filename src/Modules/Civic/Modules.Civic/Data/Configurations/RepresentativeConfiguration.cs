using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class RepresentativeConfiguration : IEntityTypeConfiguration<Representative>
{
    public void Configure(EntityTypeBuilder<Representative> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Representatives");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Party).HasMaxLength(160);
        builder.Property(x => x.Bio).HasMaxLength(2000);
        builder.Property(x => x.PhotoUrl).HasMaxLength(512);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.DeletedBy).HasMaxLength(64);

        builder.HasIndex(x => x.ElectoralDistrictId);
        builder.HasIndex(x => x.IsActive);
        // Public search always filters live, active profiles in one district.
        builder.HasIndex(x => new { x.ElectoralDistrictId, x.IsActive });
        builder.Ignore(x => x.DomainEvents);
    }
}
