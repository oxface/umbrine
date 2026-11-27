using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.PlanningAssistance;

namespace Umbrine.Growth.Persistence;

internal sealed class PlanningDraftConfiguration
    : IEntityTypeConfiguration<PlanningDraftConversationRow>
{
    public void Configure(EntityTypeBuilder<PlanningDraftConversationRow> b)
    {
        b.ToTable("planning_draft_conversations");
        b.HasKey(x => new { x.OrganizationId, x.Id });
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Version).IsConcurrencyToken();
        b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(32);
        b.Property(x => x.Status).HasMaxLength(32);
        b.Property(x => x.SkillSlug).HasMaxLength(100);
        b.Property(x => x.ProfileSlug).HasMaxLength(100);
        b.Property(x => x.SourceKey).HasMaxLength(64);
        b.Property(x => x.Proposal).HasColumnType("jsonb");
        b.Property(x => x.SelectedRequirements).HasColumnType("jsonb");
        b.HasIndex(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.RoadmapId,
            x.SkillSlug,
            x.ProfileSlug,
            x.Kind,
            x.UpdatedAt,
        });
    }
}
