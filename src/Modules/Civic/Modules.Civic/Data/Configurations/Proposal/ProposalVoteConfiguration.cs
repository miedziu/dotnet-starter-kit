using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class ProposalVoteConfiguration : IEntityTypeConfiguration<ProposalVote>
{
    public void Configure(EntityTypeBuilder<ProposalVote> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ProposalVotes");

        // One person, one vote per proposal. The handler checks first for a
        // friendly response; this key wins any concurrent race.
        builder.HasKey(x => new { x.ProposalId, x.UserIntId });
        builder.HasIndex(x => x.UserIntId);
        builder.HasOne<CivicUserProfile>()
            .WithMany()
            .HasForeignKey(x => x.UserIntId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
