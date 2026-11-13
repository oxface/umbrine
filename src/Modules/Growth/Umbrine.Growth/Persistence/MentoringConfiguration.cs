using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.Mentoring;

namespace Umbrine.Growth.Persistence;

internal sealed class RoadmapParticipantsConfiguration
    : IEntityTypeConfiguration<RoadmapParticipants>
{
    public void Configure(EntityTypeBuilder<RoadmapParticipants> builder)
    {
        builder.ToTable("roadmap_participant_sets");
        builder.HasKey(x => new { x.OrganizationId, x.PersonId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder
            .HasMany(x => x.Participants)
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.PersonId })
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Participants).AutoInclude();
    }
}

internal sealed class RoadmapParticipantConfiguration
    : IEntityTypeConfiguration<RoadmapParticipantRow>
{
    public void Configure(EntityTypeBuilder<RoadmapParticipantRow> builder)
    {
        builder.ToTable("roadmap_participants");
        builder.HasKey(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.UserId,
            x.Kind,
        });
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.DisplayName).HasMaxLength(300);
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.UserId,
            x.ParticipantPersonId,
        });
    }
}
