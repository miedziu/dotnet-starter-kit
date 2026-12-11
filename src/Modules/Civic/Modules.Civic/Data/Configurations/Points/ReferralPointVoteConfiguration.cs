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

        // One vote per user; the voter's internal id is the key, changing the
        // vote updates the same row. It is a foreign key, never generated here.
        builder.HasKey(x => x.UserIntId);
        builder.Property(x => x.UserIntId).ValueGeneratedNever();
        builder.HasOne<CivicUserProfile>()
            .WithMany()
            .HasForeignKey(x => x.UserIntId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
