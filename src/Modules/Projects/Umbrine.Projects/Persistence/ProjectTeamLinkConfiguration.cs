using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.Catalogue;
using Umbrine.Projects.Teams;

namespace Umbrine.Projects.Persistence;

internal sealed class ProjectTeamLinkConfiguration : IEntityTypeConfiguration<ProjectTeamLink>
{
    public void Configure(EntityTypeBuilder<ProjectTeamLink> builder)
    {
        builder.ToTable("project_teams");
        builder.HasKey(link => new
        {
            link.OrganizationId,
            link.TeamId,
            link.ProjectId,
        });
        builder
            .HasOne<ProjectDefinition>()
            .WithMany()
            .HasForeignKey(link => new { link.OrganizationId, link.ProjectId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
