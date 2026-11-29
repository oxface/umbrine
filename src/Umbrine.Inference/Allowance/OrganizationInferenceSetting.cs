using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Umbrine.Inference.Allowance;

internal sealed class OrganizationInferenceSetting
{
    public Guid OrganizationId { get; init; }
    public bool IsEnabled { get; set; } = true;
    public long Version { get; set; }
}

internal sealed class OrganizationInferenceSettingConfiguration
    : IEntityTypeConfiguration<OrganizationInferenceSetting>
{
    public void Configure(EntityTypeBuilder<OrganizationInferenceSetting> builder)
    {
        builder.ToTable("organization_settings", "inference");
        builder.HasKey(row => row.OrganizationId);
        builder.Property(row => row.OrganizationId).ValueGeneratedNever();
        builder.Property(row => row.Version).IsConcurrencyToken();
    }
}
