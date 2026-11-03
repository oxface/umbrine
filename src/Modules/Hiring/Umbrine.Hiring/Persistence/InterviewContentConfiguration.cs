using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.Hiring.Persistence;

internal sealed class InterviewContentConfiguration : IEntityTypeConfiguration<InterviewContentItem>
{
    public void Configure(EntityTypeBuilder<InterviewContentItem> builder)
    {
        builder.ToTable("interview_content");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}

internal sealed class InterviewContentRevisionConfiguration
    : IEntityTypeConfiguration<InterviewContentRevisionRow>
{
    public void Configure(EntityTypeBuilder<InterviewContentRevisionRow> builder)
    {
        builder.ToTable("interview_content_revisions");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.ItemId,
            x.Number,
        });
        builder.Property(x => x.Name).HasMaxLength(200).UseCollation("C");
        builder.ComplexProperty(
            x => x.Content,
            content =>
            {
                content.ToJson("ContentJson");
                InterviewContentJson.ConfigureDraft(content);
            }
        );
        builder.Property(x => x.Context).HasMaxLength(128000);
        builder
            .HasOne<InterviewContentItem>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ItemId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
