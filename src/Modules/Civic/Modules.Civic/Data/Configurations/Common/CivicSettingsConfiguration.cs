using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class CivicSettingsConfiguration : IEntityTypeConfiguration<CivicSetting>
{
    public void Configure(EntityTypeBuilder<CivicSetting> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CivicSettings");

        builder.HasKey(x => x.Key);
        builder.Property(x => x.Key).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Value);
    }
}
