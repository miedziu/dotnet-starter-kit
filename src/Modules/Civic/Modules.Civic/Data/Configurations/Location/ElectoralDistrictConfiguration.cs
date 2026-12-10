using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class ElectoralDistrictConfiguration : IEntityTypeConfiguration<ElectoralDistrict>
{
    public void Configure(EntityTypeBuilder<ElectoralDistrict> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ElectoralDistricts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(8);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(160);
        builder.Property(x => x.SeatCity).HasMaxLength(120);
        builder.Property(x => x.DeletedBy).HasMaxLength(64);

        // 1-41 is the legal range; the unique index makes the seeder idempotent
        // and stops an operator creating a 42nd district by accident.
        builder.HasIndex(x => x.Number).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsDeleted\" = FALSE");
        builder.Ignore(x => x.DomainEvents);
    }
}
