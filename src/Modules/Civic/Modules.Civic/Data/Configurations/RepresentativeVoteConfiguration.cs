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
        builder.HasKey(x => x.Id);

        // One vote total per user; moving it updates the same row.
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasIndex(x => x.RepresentativeId);
        builder.Ignore(x => x.DomainEvents);
    }
}
