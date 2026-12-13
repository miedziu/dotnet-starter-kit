using FSH.Modules.Civic.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FSH.Modules.Civic.Data.Configurations;

public sealed class CivicUserProfileConfiguration : IEntityTypeConfiguration<CivicUserProfile>
{
    public void Configure(EntityTypeBuilder<CivicUserProfile> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("UserProfiles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.RegistrationToken).HasMaxLength(128);
        builder.Property(x => x.UserName).HasMaxLength(50);
        builder.Property(x => x.FirstName).HasMaxLength(100);
        builder.Property(x => x.LastName).HasMaxLength(100);
        builder.Property(x => x.DisplayName).HasMaxLength(220);
        builder.Property(x => x.TermsVersion).HasMaxLength(50);
        builder.Property(x => x.PrivacyVersion).HasMaxLength(50);
        builder.Property(x => x.DocumentsAcceptedIpAddress).HasMaxLength(64);

        builder.HasIndex(x => x.RegistrationToken).IsUnique();
        builder.HasIndex(x => x.UserName).IsUnique();
        builder.Ignore(x => x.DomainEvents);
    }
}
