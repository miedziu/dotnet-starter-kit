using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class VoivodeshipConfiguration : IEntityTypeConfiguration<Voivodeship>
{
    public void Configure(EntityTypeBuilder<Voivodeship> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Voivodeships");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(25);
        builder.Ignore(x => x.DomainEvents);
    }
}
