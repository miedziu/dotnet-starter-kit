using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class DemandVoteConfiguration : IEntityTypeConfiguration<DemandVote>
{
    public void Configure(EntityTypeBuilder<DemandVote> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("DemandVotes");
        builder.HasKey(x => x.Id);

        // One person, one vote per demand. The handler checks first for a
        // friendly response; this index wins any concurrent race.
        builder.HasIndex(x => new { x.DemandId, x.UserId }).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.Ignore(x => x.DomainEvents);
    }
}
