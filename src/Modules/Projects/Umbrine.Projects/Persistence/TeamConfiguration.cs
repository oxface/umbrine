using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Projects.Teams;

namespace Umbrine.Projects.Persistence;

internal sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("teams");
        builder.HasKey(team => new { team.OrganizationId, team.Id });
        builder.Property(team => team.Name).HasMaxLength(200);
        builder.Property(team => team.Version).IsConcurrencyToken();
        builder
            .HasMany(team => team.Members)
            .WithOne()
            .HasForeignKey(member => new { member.OrganizationId, member.TeamId });
        builder.Navigation(team => team.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder
            .HasMany(team => team.ProjectLinks)
            .WithOne()
            .HasForeignKey(link => new { link.OrganizationId, link.TeamId });
        builder
            .Navigation(team => team.ProjectLinks)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
