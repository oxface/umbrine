using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.Persistence;

internal sealed class RoadmapConfiguration : IEntityTypeConfiguration<Roadmap>
{
    public void Configure(EntityTypeBuilder<Roadmap> builder)
    {
        builder.ToTable("roadmaps");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.Id,
        });
        builder
            .HasIndex(x => new { x.OrganizationId, x.PersonId })
            .IsUnique()
            .HasFilter("\"State\" = 'Active'");
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.ComplexProperty(
            x => x.Content,
            content =>
            {
                content.ToJson();
                content.ComplexProperty(x => x.TargetProfile, profile => profile.IsRequired(false));
                content.ComplexCollection(x => x.Baselines);
            }
        );
    }
}

internal sealed class RoadmapObjectiveConfiguration : IEntityTypeConfiguration<RoadmapObjective>
{
    public void Configure(EntityTypeBuilder<RoadmapObjective> builder)
    {
        builder.ToTable("roadmap_objectives");
        builder.HasKey(x => new { x.OrganizationId, x.Id });
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Slug).HasMaxLength(100).UseCollation("C");
        builder.HasIndex(x => new { x.OrganizationId, x.Slug }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.RoadmapId });
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.CompletionDescription).HasMaxLength(16000);
        builder.Property(x => x.CancellationReason).HasMaxLength(16000);
        builder
            .HasOne<Roadmap>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.RoadmapId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ComplexProperty(
            x => x.Content,
            content =>
            {
                content.ToJson();
                content.ComplexCollection(x => x.Requirements);
                content.ComplexCollection(
                    x => x.Progress,
                    progress => progress.ComplexCollection(x => x.Evidence)
                );
            }
        );
    }
}
