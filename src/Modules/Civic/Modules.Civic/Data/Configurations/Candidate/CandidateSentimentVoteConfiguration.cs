using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class CandidateSentimentVoteConfiguration : IEntityTypeConfiguration<CandidateSentimentVote>
{
    public void Configure(EntityTypeBuilder<CandidateSentimentVote> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CandidateSentimentVotes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.UserIntId).ValueGeneratedNever();
        builder.Property(x => x.Note).HasMaxLength(CandidateSentimentVote.MaxNoteLength);
        builder.HasIndex(x => new { x.CandidateId, x.UserIntId }).IsUnique();
        builder.HasIndex(x => x.CandidateId);
        builder.HasOne<Candidate>()
            .WithMany()
            .HasForeignKey(x => x.CandidateId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CivicUserProfile>()
            .WithMany()
            .HasForeignKey(x => x.UserIntId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
