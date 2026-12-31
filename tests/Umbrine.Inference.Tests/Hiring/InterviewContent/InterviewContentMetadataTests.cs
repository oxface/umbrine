using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.InterviewContent;

namespace Umbrine.InferenceTests.Hiring.InterviewContent;

public sealed class InterviewContentMetadataTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1441)]
    public void InterviewContentTiming_InvalidEstimate_RejectsDraft(int minutes) =>
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentRules.ValidateText(
                new("", "", "", "", "", "") { EstimatedMinutes = minutes },
                false
            )
        );

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Node.js backend; not Python/Java/.NET.\nKubernetes (k8s).")]
    public void InterviewContentContext_DescriptiveNotes_AcceptsWithoutVocabulary(string? notes) =>
        InterviewContentRules.ValidateText(
            new("", "", "", "", "", "") { TechnologyContext = notes },
            false
        );

    [Fact]
    public void InterviewContentContext_ExcessiveNotes_RejectsDraft() =>
        Assert.Throws<HiringValidationException>(() =>
            InterviewContentRules.ValidateText(
                new("", "", "", "", "", "") { TechnologyContext = new string('x', 8001) },
                false
            )
        );
}
