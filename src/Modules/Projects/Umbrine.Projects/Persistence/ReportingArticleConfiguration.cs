using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.Catalogue;

namespace Umbrine.Projects.Persistence;

internal sealed class ReportingArticleConfiguration : IEntityTypeConfiguration<ReportingArticle>
{
    public void Configure(EntityTypeBuilder<ReportingArticle> builder)
    {
        builder.ToTable("articles");
        builder.HasKey(article => new { article.OrganizationId, article.Id });
        builder.Property(article => article.Name).HasMaxLength(200);
    }
}
