using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Openings;

namespace Umbrine.Hiring.Persistence;

internal sealed class OpeningBlueprintConversationRow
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
    public OpeningBlueprintContent? Proposal { get; set; }
    public string InputSourceVersion { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class OpeningBlueprintConversationConfiguration
    : IEntityTypeConfiguration<OpeningBlueprintConversationRow>
{
    public void Configure(EntityTypeBuilder<OpeningBlueprintConversationRow> builder)
    {
        builder.ToTable("opening_blueprint_conversations");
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
        builder.ComplexProperty(
            x => x.Proposal,
            proposal =>
            {
                proposal.ToJson("ProposalJson").IsRequired(false);
                OpeningBlueprintJson.Configure(proposal);
            }
        );
        builder.Property(x => x.InputSourceVersion).HasMaxLength(64);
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

internal static class OpeningBlueprintJson
{
    internal static void Configure(ComplexPropertyBuilder<OpeningBlueprintContent> content)
    {
        content.Ignore(x => x.Sections);
        content.ComplexCollection<List<OpeningBlueprintSection>, OpeningBlueprintSection>(
            "sections",
            sections =>
            {
                sections.HasJsonPropertyName(nameof(OpeningBlueprintContent.Sections));
                sections.Ignore(x => x.CriterionSlugs);
                sections
                    .PrimitiveCollection<List<string>>("criterionSlugs")
                    .HasJsonPropertyName(nameof(OpeningBlueprintSection.CriterionSlugs));
            }
        );
    }
}
