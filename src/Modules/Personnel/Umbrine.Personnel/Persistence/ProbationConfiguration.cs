using System.Linq.Expressions;
using Gloaming.Tenancy.EntityFrameworkCore;
using Gloaming.Tenancy.EntityFrameworkCore.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Personnel.Persistence;

internal sealed class ProbationPresetRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public long Version { get; set; } = 1;
    public required string Name { get; set; }
    public int DurationDays { get; set; }
    public ProbationPlanRow Plan { get; init; } = new();
    private readonly List<ProbationCheckInRow<ProbationPresetRow>> checkIns = [];
    private readonly List<ProbationStageRow<ProbationPresetRow>> stages = [];
    public IReadOnlyList<ProbationCheckInRow<ProbationPresetRow>> CheckIns => checkIns.AsReadOnly();
    public IReadOnlyList<ProbationStageRow<ProbationPresetRow>> Stages => stages.AsReadOnly();

    internal ProbationPlan ReadPlan() => Plan.ReadPlan(checkIns, stages);

    internal void SetPlan(ProbationPlan plan) =>
        Plan.ReplaceWith(plan, OrganizationId, Id, checkIns, stages);
}

internal sealed class ProbationCaseRow
{
    public Guid OrganizationId { get; init; }
    public Guid Id { get; init; }
    public Guid PersonId { get; init; }
    public Guid? EmploymentPeriodId { get; init; }
    public Guid PresetId { get; init; }
    public DateOnly StartOn { get; init; }
    public DateOnly OriginalEndOn { get; init; }
    public DateOnly EndOn { get; set; }
    public ProbationState State { get; set; } = ProbationState.Active;
    public ProbationOutcome? Outcome { get; set; }
    public long Version { get; set; } = 1;
    public Guid? SupportingReviewId { get; set; }
    public Guid? MentorUserId { get; set; }
    public Guid? ConsolidatorUserId { get; set; }
    public Guid? ApproverUserId { get; set; }
    public string HrNotes { get; set; } = "";
    public ProbationPlanRow Plan { get; init; } = new();
    private readonly List<ProbationCheckInRow<ProbationCaseRow>> checkIns = [];
    private readonly List<ProbationStageRow<ProbationCaseRow>> stages = [];
    public IReadOnlyList<ProbationCheckInRow<ProbationCaseRow>> CheckIns => checkIns.AsReadOnly();
    public IReadOnlyList<ProbationStageRow<ProbationCaseRow>> Stages => stages.AsReadOnly();

    internal ProbationPlan ReadPlan() => Plan.ReadPlan(checkIns, stages);

    internal ProbationCaseSetup ReadSetup() =>
        new(ReadPlan(), MentorUserId, ConsolidatorUserId, ApproverUserId, HrNotes);

    internal void SetSetup(ProbationCaseSetup setup)
    {
        Plan.ReplaceWith(setup.Plan, OrganizationId, Id, checkIns, stages);
        MentorUserId = setup.MentorUserId;
        ConsolidatorUserId = setup.ConsolidatorUserId;
        ApproverUserId = setup.ApproverUserId;
        HrNotes = setup.HrNotes;
    }
}

internal sealed class ProbationPlanRow
{
    public string Expectations { get; private set; } = "";
    public int PreparationLeadDays { get; private set; }
    public int DueOffsetDays { get; private set; }
    public ProbationReviewScope Scope { get; private set; }
    public string? ProfileSlug { get; private set; }
    public int? ProfileRevision { get; private set; }

    internal void ReplaceWith<TOwner>(
        ProbationPlan plan,
        Guid organizationId,
        Guid ownerId,
        List<ProbationCheckInRow<TOwner>> checkIns,
        List<ProbationStageRow<TOwner>> stages
    )
    {
        Expectations = plan.Expectations;
        PreparationLeadDays = plan.Review.PreparationLeadDays;
        DueOffsetDays = plan.Review.DueOffsetDays;
        Scope = plan.Review.Scope;
        ProfileSlug = plan.Review.ProfileSlug;
        ProfileRevision = plan.Review.ProfileRevision;

        checkIns.Clear();
        checkIns.AddRange(
            plan.CheckIns.Select(
                (x, index) =>
                    new ProbationCheckInRow<TOwner>
                    {
                        OrganizationId = organizationId,
                        OwnerId = ownerId,
                        Id = Guid.NewGuid(),
                        Position = index,
                        Name = x.Name,
                        Day = x.Day,
                    }
            )
        );
        stages.Clear();
        stages.AddRange(
            plan.Review.Stages.Select(
                (x, index) =>
                    new ProbationStageRow<TOwner>
                    {
                        OrganizationId = organizationId,
                        OwnerId = ownerId,
                        Id = Guid.NewGuid(),
                        Position = index,
                        Name = x.Name,
                        Role = x.Role,
                    }
            )
        );
    }

    internal ProbationPlan ReadPlan<TOwner>(
        IReadOnlyList<ProbationCheckInRow<TOwner>> checkIns,
        IReadOnlyList<ProbationStageRow<TOwner>> stages
    ) =>
        new(
            Expectations,
            checkIns
                .OrderBy(x => x.Position)
                .Select(x => new ProbationCheckIn(x.Name, x.Day))
                .ToArray(),
            new(
                PreparationLeadDays,
                DueOffsetDays,
                Scope,
                ProfileSlug,
                ProfileRevision,
                stages
                    .OrderBy(x => x.Position)
                    .Select(x => new ProbationStage(x.Name, x.Role))
                    .ToArray()
            )
        );
}

internal sealed class ProbationCheckInRow<TOwner>
{
    public Guid OrganizationId { get; init; }
    public Guid OwnerId { get; init; }
    public Guid Id { get; init; }
    public int Position { get; init; }
    public required string Name { get; init; }
    public int Day { get; init; }
}

internal sealed class ProbationStageRow<TOwner>
{
    public Guid OrganizationId { get; init; }
    public Guid OwnerId { get; init; }
    public Guid Id { get; init; }
    public int Position { get; init; }
    public required string Name { get; init; }
    public ProbationStageRole Role { get; init; }
}

internal static class ProbationConfiguration
{
    internal static void ConfigureProbation(
        this ModelBuilder modelBuilder,
        Expression<Func<Guid>> requiredOrganization
    )
    {
        var presets = modelBuilder.Entity<ProbationPresetRow>();
        presets.ToTable("probation_presets");
        presets.HasKey(x => new { x.OrganizationId, x.Id });
        presets.Property(x => x.Name).HasMaxLength(160);
        presets.HasIndex(x => new { x.OrganizationId, x.Name });
        presets.Property(x => x.Version).IsConcurrencyToken();
        presets.ComplexProperty(
            x => x.Plan,
            plan => plan.Property(x => x.Expectations).HasMaxLength(8000)
        );
        ConfigureCollections(modelBuilder, presets, "probation_preset", requiredOrganization);

        var cases = modelBuilder.Entity<ProbationCaseRow>();
        cases.ToTable("probation_cases");
        cases.HasKey(x => new { x.OrganizationId, x.Id });
        cases
            .HasOne<PersonRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.PersonId });
        cases
            .HasOne<ProbationPresetRow>()
            .WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.PresetId });
        cases.HasIndex(x => new
        {
            x.OrganizationId,
            x.PersonId,
            x.StartOn,
        });
        cases
            .HasIndex(x => new { x.OrganizationId, x.PersonId })
            .IsUnique()
            .HasFilter("\"State\" = 1");
        cases
            .HasOne<EmploymentPeriodRow>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.OrganizationId,
                x.PersonId,
                x.EmploymentPeriodId,
            })
            .HasPrincipalKey(x => new
            {
                x.OrganizationId,
                x.PersonId,
                x.Id,
            });
        cases
            .HasIndex(x => new { x.OrganizationId, x.EmploymentPeriodId })
            .IsUnique()
            .HasFilter("\"EmploymentPeriodId\" IS NOT NULL AND \"State\" <> 3");
        cases.Property(x => x.Version).IsConcurrencyToken();
        cases.Property(x => x.HrNotes).HasMaxLength(8000);
        cases.ComplexProperty(
            x => x.Plan,
            plan => plan.Property(x => x.Expectations).HasMaxLength(8000)
        );
        ConfigureCollections(modelBuilder, cases, "probation_case", requiredOrganization);
    }

    private static void ConfigureCollections<TOwner>(
        ModelBuilder modelBuilder,
        EntityTypeBuilder<TOwner> owner,
        string tablePrefix,
        Expression<Func<Guid>> requiredOrganization
    )
        where TOwner : class
    {
        var checkIns = modelBuilder.Entity<ProbationCheckInRow<TOwner>>();
        checkIns.ToTable($"{tablePrefix}_check_ins");
        checkIns.HasKey(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.Id,
        });
        checkIns.Property(x => x.Id).ValueGeneratedNever();
        checkIns.Property(x => x.Name).HasMaxLength(160);
        checkIns
            .HasTenantOwnership(x => x.OrganizationId, requiredOrganization, "OrganizationScope")
            .HasRls();
        owner
            .HasMany<ProbationCheckInRow<TOwner>>(nameof(ProbationPresetRow.CheckIns))
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.OwnerId });
        owner
            .Navigation(nameof(ProbationPresetRow.CheckIns))
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();

        var stages = modelBuilder.Entity<ProbationStageRow<TOwner>>();
        stages.ToTable($"{tablePrefix}_stages");
        stages.HasKey(x => new
        {
            x.OrganizationId,
            x.OwnerId,
            x.Id,
        });
        stages.Property(x => x.Id).ValueGeneratedNever();
        stages.Property(x => x.Name).HasMaxLength(160);
        stages
            .HasTenantOwnership(x => x.OrganizationId, requiredOrganization, "OrganizationScope")
            .HasRls();
        owner
            .HasMany<ProbationStageRow<TOwner>>(nameof(ProbationPresetRow.Stages))
            .WithOne()
            .HasForeignKey(x => new { x.OrganizationId, x.OwnerId });
        owner
            .Navigation(nameof(ProbationPresetRow.Stages))
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
