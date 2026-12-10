using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class CivicReferralConfiguration : IEntityTypeConfiguration<CivicReferral>
{
    public void Configure(EntityTypeBuilder<CivicReferral> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Referrals");

        // The pair itself is the key: a new referred user may have several
        // referrer users, but never the same referrer user twice.
        builder.HasKey(x => new { x.ReferrerUserIntId, x.NewReferredUserIntId });
        builder.HasIndex(x => x.NewReferredUserIntId);
    }
}
