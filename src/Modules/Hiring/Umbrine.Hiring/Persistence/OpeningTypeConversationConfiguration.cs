using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Hiring.OpeningTypes;

namespace Umbrine.Hiring.Persistence;

internal sealed class OpeningTypeConversationRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid OpeningTypeId { get; init; }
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
    public string? ProposalJson { get; set; }
    public string CatalogueJson { get; set; } = "{}";
    public DateTimeOffset UpdatedAt { get; set; }
}

internal sealed class OpeningTypeConversationConfiguration
    : IEntityTypeConfiguration<OpeningTypeConversationRow>
{
    public void Configure(EntityTypeBuilder<OpeningTypeConversationRow> builder)
    {
        builder.ToTable("opening_type_conversations");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.OpeningTypeId,
            x.OwnerId,
            x.UpdatedAt,
        });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.ProposalJson).HasColumnType("jsonb");
        builder.Property(x => x.CatalogueJson).HasColumnType("jsonb");
        builder.Property(x => x.Status).HasMaxLength(30);
        builder.Property(x => x.WorkflowVersion).HasMaxLength(100);
        builder.Property(x => x.Model).HasMaxLength(100);
        builder.Property(x => x.Deployment).HasMaxLength(100);
        builder
            .HasOne<OpeningType>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.OpeningTypeId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
