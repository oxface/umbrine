using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings;

namespace Umbrine.Hiring.Persistence;

internal sealed class OpeningConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid OpeningId { get; init; }
    public Guid OwnerId { get; init; }
    public long Version { get; set; } = 1;
    public long InputVersion { get; set; }
    public string Status { get; set; } = "review";
    public string WorkflowVersion { get; init; } = "";
    public string Model { get; init; } = "";
    public string Deployment { get; set; } = "";
    public string? CheckpointId { get; set; }
    public string? SessionId { get; set; }
    public string? RequestId { get; set; }
    public OpeningProposal? Proposal { get; set; }
    public IList<RatingScaleLevel> RatingScale { get; set; } = new List<RatingScaleLevel>();
    public IList<CriterionCatalogueEntry> Catalogue { get; set; } =
        new List<CriterionCatalogueEntry>();
    public IList<OpeningTypeCatalogueEntry> TypeCatalogue { get; set; } =
        new List<OpeningTypeCatalogueEntry>();
    public string SourceVersion { get; set; } = "";

    /// <summary>The source fingerprint the native working history and latest proposal were built from.</summary>
    /// <remarks>Equals <see cref="SourceVersion"/> until Apply changes the Opening's sources: Apply records the
    /// adopted fingerprint for staleness, but keeps this one, so the next refinement starts a fresh session.</remarks>
    public string ContextSourceVersion { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class OpeningConversationConfiguration
    : IEntityTypeConfiguration<OpeningConversationRow>
{
    public void Configure(EntityTypeBuilder<OpeningConversationRow> builder)
    {
        builder.ToTable("opening_conversations");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.OpeningId,
            x.OwnerId,
            x.UpdatedAt,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        HiringConversationJson.ConfigureProposal(builder.ComplexProperty(x => x.Proposal));
        builder.ComplexCollection(x => x.RatingScale).ToJson("RatingScaleJson");
        HiringConversationJson.ConfigureCatalogue(builder.ComplexCollection(x => x.Catalogue));
        HiringConversationJson.ConfigureTypeCatalogue(
            builder.ComplexCollection(x => x.TypeCatalogue)
        );
        builder.Property(x => x.SourceVersion).HasMaxLength(64);
        builder.Property(x => x.ContextSourceVersion).HasMaxLength(64);
        builder.Property(x => x.Status).HasMaxLength(30);
        builder.Property(x => x.WorkflowVersion).HasMaxLength(100);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.Deployment).HasMaxLength(100);
        builder
            .HasOne<Opening>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
