using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Handbook.Pages;

namespace Umbrine.Handbook.Persistence;

internal sealed class HandbookPageConfiguration : IEntityTypeConfiguration<HandbookPage>
{
    internal const string SlugIndex = "ux_handbook_pages_organization_slug";

    public void Configure(EntityTypeBuilder<HandbookPage> builder)
    {
        builder.ToTable("pages");
        builder.HasKey(page => new { page.OrganizationId, page.Id });
        builder.Property(page => page.Id).ValueGeneratedNever();
        builder.Property(page => page.Slug).HasMaxLength(HandbookPage.SlugLimit).UseCollation("C");
        builder
            .HasIndex(page => new { page.OrganizationId, page.Slug })
            .HasDatabaseName(SlugIndex)
            .IsUnique();
        builder.Property(page => page.Version).IsConcurrencyToken();
        builder.Property(page => page.ReviewVersion).IsConcurrencyToken();
        builder.ComplexProperty(
            page => page.Review!,
            review =>
            {
                review.IsRequired(false);
                review.Property(state => state.Reason).HasMaxLength(2000);
            }
        );
        builder.ComplexProperty(page => page.Draft, draft => ConfigureContent(draft, "Draft"));
        builder.ComplexProperty(
            page => page.Published!,
            published =>
            {
                published.IsRequired(false);
                ConfigureContent(published, "Published");
            }
        );
    }

    private static void ConfigureContent(
        ComplexPropertyBuilder<HandbookPageContent> builder,
        string prefix
    )
    {
        builder
            .Property(content => content.Title)
            .HasColumnName(prefix + "Title")
            .HasMaxLength(HandbookPageContent.TitleLimit);
        builder
            .Property(content => content.Section)
            .HasColumnName(prefix + "Section")
            .HasMaxLength(HandbookPageContent.SectionLimit);
        builder.Property(content => content.Position).HasColumnName(prefix + "Position");
        builder
            .Property(content => content.Markdown)
            .HasColumnName(prefix + "Markdown")
            .HasColumnType("text");
    }
}
