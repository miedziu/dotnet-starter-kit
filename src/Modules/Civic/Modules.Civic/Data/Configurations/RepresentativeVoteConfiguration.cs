using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class RepresentativeVoteConfiguration : IEntityTypeConfiguration<RepresentativeVote>
{
    public void Configure(EntityTypeBuilder<RepresentativeVote> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("RepresentativeVotes");

        // One vote total per user; the voter's internal id is the key, moving
        // the vote updates the same row. It is a foreign key, never generated here.
        builder.HasKey(x => x.UserIntId);
        builder.Property(x => x.UserIntId).ValueGeneratedNever();
        builder.HasIndex(x => x.RepresentativeId);
    }
}
