using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class ProposalApprovalConfiguration : IEntityTypeConfiguration<ProposalApproval>
{
    public void Configure(EntityTypeBuilder<ProposalApproval> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ProposalApprovals");

        // One approval record per user per proposal; switching updates the row.
        builder.HasKey(x => new { x.ProposalId, x.UserIntId });
        builder.Property(x => x.UserIntId).ValueGeneratedNever();
        builder.HasIndex(x => x.UserIntId);
        builder.HasOne<CivicUserProfile>()
            .WithMany()
            .HasForeignKey(x => x.UserIntId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
