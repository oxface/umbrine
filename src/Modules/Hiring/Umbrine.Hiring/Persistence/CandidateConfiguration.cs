using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Candidates;

namespace Umbrine.Hiring.Persistence;

internal sealed class CandidateConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        builder.ToTable("candidates");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Slug).HasMaxLength(100);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("C");
        builder.Property(x => x.Email).HasMaxLength(320);
        builder.Property(x => x.ExternalReference).HasMaxLength(2000);
        builder.Property(x => x.ExternalSystem).HasMaxLength(100);
        builder.Property(x => x.CvText).HasMaxLength(250000);
        builder.Property(x => x.BackgroundNotes).HasMaxLength(128000);
    }
}
