using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Tags");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).IsRequired().HasMaxLength(Tag.MaxNameLength);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}

public sealed class ProposalTagConfiguration : IEntityTypeConfiguration<ProposalTag>
{
    public void Configure(EntityTypeBuilder<ProposalTag> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ProposalTags");
        builder.HasKey(x => new { x.ProposalId, x.TagId });
        builder.Property(x => x.ProposalId).ValueGeneratedNever();
        builder.Property(x => x.TagId).ValueGeneratedNever();
        builder.HasOne<Proposal>()
            .WithMany()
            .HasForeignKey(x => x.ProposalId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tag>()
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CandidateTagConfiguration : IEntityTypeConfiguration<CandidateTag>
{
    public void Configure(EntityTypeBuilder<CandidateTag> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CandidateTags");
        builder.HasKey(x => new { x.CandidateId, x.TagId });
        builder.Property(x => x.CandidateId).ValueGeneratedNever();
        builder.Property(x => x.TagId).ValueGeneratedNever();
        builder.HasOne<Candidate>()
            .WithMany()
            .HasForeignKey(x => x.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tag>()
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
