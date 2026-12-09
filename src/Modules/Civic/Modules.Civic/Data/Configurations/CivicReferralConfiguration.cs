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
        builder.HasKey(x => x.Id);

        // A user can be referred at most once; the index wins any race.
        builder.HasIndex(x => x.ReferredUserId).IsUnique();
        builder.HasIndex(x => x.ReferrerUserId);
        builder.Ignore(x => x.DomainEvents);
    }
}
