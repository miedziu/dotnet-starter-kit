using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class CandidateVoteConfiguration : IEntityTypeConfiguration<CandidateVote>
{
    public void Configure(EntityTypeBuilder<CandidateVote> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CandidateVotes");

        // One vote per user per election; moving the vote updates the same row.
        // UserIntId is a foreign key by convention, never generated here.
        builder.HasKey(x => new { x.ElectionId, x.UserIntId });
        builder.Property(x => x.ElectionId).IsRequired().HasMaxLength(64);
        builder.Property(x => x.UserIntId).ValueGeneratedNever();
        builder.HasIndex(x => x.CandidateId);
    }
}
