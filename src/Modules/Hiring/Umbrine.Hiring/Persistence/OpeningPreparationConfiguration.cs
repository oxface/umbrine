using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Openings.Preparation;

namespace Umbrine.Hiring.Persistence;

internal sealed class OpeningPreparationConfiguration : IEntityTypeConfiguration<OpeningPreparation>
{
    public void Configure(EntityTypeBuilder<OpeningPreparation> builder)
    {
        builder.ToTable("opening_preparations");
        builder.HasKey(x => new { x.OrganizationId, x.OpeningId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.ReviewedFingerprint).HasMaxLength(64);
        builder.Property(x => x.ReviewedByName).HasMaxLength(200);
        builder.Property(x => x.ReviewComment).HasMaxLength(8000);
        builder
            .HasOne<Openings.Opening>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId });
    }
}
