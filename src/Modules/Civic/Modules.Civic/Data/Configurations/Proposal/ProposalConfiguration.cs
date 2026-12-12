using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Proposals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(4000);
        builder.Property(x => x.BodyMarkdown).HasMaxLength(20000);
        builder.Property(x => x.DeletedBy).HasMaxLength(64);

        builder.HasIndex(x => x.IsPublished);
        builder.HasIndex(x => new { x.ScopeLevel, x.ScopeId });
        builder.HasIndex(x => x.AuthorUserIntId);
        builder.HasOne<CivicUserProfile>()
            .WithMany()
            .HasForeignKey(x => x.AuthorUserIntId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.CreatedAtUtc);
        builder.Ignore(x => x.DomainEvents);
    }
}
