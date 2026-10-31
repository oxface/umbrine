using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.InferenceTests.Hiring.Criteria;

namespace Umbrine.InferenceTests.Hiring;

public sealed class AuthoringInputTests
{
    [Theory]
    [InlineData(false, 60000)]
    [InlineData(true, 60000)]
    [InlineData(false, 300000)]
    [InlineData(true, 300000)]
    public void AuthoringInput_LargeNotesWithinContext_PreservesEntireMessage(
        bool openingType,
        int characters
    )
    {
        var notes = new string('x', characters) + "end-of-pasted-notes";
        var message = openingType
            ? OpeningTypeDraftAgent.CreateMessage(
                new(new("", "", "", []), notes, CriterionRatingScales.Proficiency)
            )
            : CriterionDraftAgent.CreateMessage(new("", CriterionExamples.Draft, notes));
        Assert.Contains(notes, message.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AuthoringInput_CombinedContextExceedsBudget_RejectsBeforeInference(bool openingType)
    {
        var backgroundNotes = new string('x', 300000);
        var instruction = new string('y', 300000);
        Assert.Throws<ArgumentException>(() =>
            openingType
                ? OpeningTypeDraftAgent.CreateMessage(
                    new(
                        new("", "", backgroundNotes, []),
                        instruction,
                        CriterionRatingScales.Proficiency
                    )
                )
                : CriterionDraftAgent.CreateMessage(
                    new(backgroundNotes, CriterionExamples.Draft, instruction)
                )
        );
    }
}
