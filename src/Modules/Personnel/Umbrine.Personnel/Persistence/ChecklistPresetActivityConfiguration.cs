using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Checklists;

namespace Umbrine.Personnel.Persistence;

internal sealed class ChecklistPresetActivityConfiguration
    : IEntityTypeConfiguration<ChecklistPresetActivityRecord>
{
    public void Configure(EntityTypeBuilder<ChecklistPresetActivityRecord> builder)
    {
        builder.ToTable("checklist_preset_activities");
        builder.HasKey(item => new { item.OrganizationId, item.Id });
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Title).HasMaxLength(160);
        builder.HasIndex(item => new
        {
            item.OrganizationId,
            item.PresetId,
            item.Position,
        });
    }
}
