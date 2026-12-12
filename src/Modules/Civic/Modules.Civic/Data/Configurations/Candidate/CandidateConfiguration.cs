using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class CandidateConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Candidates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(160);
        builder.Property(x => x.ElectionId).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Party).HasMaxLength(160);
        builder.Property(x => x.Bio).HasMaxLength(2000);
        builder.Property(x => x.BodyMarkdown).HasMaxLength(20000);
        builder.Property(x => x.PhotoUrl).HasMaxLength(512);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.DeletedBy).HasMaxLength(64);

        builder.HasIndex(x => x.ElectoralDistrictId);
        builder.HasIndex(x => x.IsActive);
        builder.HasIndex(x => new { x.ElectionId, x.IsActive });
        // At most one candidate profile per registered user per election,
        // including soft-deleted rows (reactivation restores the same row).
        builder.HasIndex(x => new { x.UserIntId, x.ElectionId }).IsUnique();
        builder.HasOne<CivicUserProfile>()
            .WithMany()
            .HasForeignKey(x => x.UserIntId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Ignore(x => x.DomainEvents);
    }
}
