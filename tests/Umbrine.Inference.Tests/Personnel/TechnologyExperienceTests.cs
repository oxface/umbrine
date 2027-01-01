using Umbrine.Personnel.Technology;

namespace Umbrine.InferenceTests.Personnel;

public sealed class TechnologyExperienceTests
{
    [Fact]
    public void Unit_ReturnedTechnologyArray_DoesNotMutateAggregate()
    {
        var today = new DateOnly(2026, 11, 26);
        var entry = TechnologyExperienceEntry.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new(["Kubernetes"], null, null, "Operate a cluster", today, null),
            today
        );
        var detail = entry.Detail();
        detail.Technologies[0] = "Unvalidated replacement";
        Assert.Equal("Kubernetes", Assert.Single(entry.Detail().Technologies));
    }
}
