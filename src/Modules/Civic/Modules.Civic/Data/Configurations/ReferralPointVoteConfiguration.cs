using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class ReferralPointVoteConfiguration : IEntityTypeConfiguration<ReferralPointVote>
{
    public void Configure(EntityTypeBuilder<ReferralPointVote> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ReferralPointVotes");
        builder.HasKey(x => x.Id);

        // One vote per user; changing it updates the same row.
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.Ignore(x => x.DomainEvents);
    }
}
