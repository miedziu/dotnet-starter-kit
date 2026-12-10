using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class DistrictConfiguration : IEntityTypeConfiguration<District>
{
    public void Configure(EntityTypeBuilder<District> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Districts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(25);

        builder.HasIndex(x => x.VoivodeshipCode);
        builder.HasIndex(x => x.ElectoralDistrictId);
        builder.Ignore(x => x.DomainEvents);
    }
}
