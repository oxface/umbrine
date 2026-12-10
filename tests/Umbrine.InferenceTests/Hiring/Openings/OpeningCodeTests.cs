using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Openings;

namespace Umbrine.InferenceTests.Hiring.Openings;

public sealed class OpeningCodeTests
{
    private static readonly OpeningSource Unlinked = new(null, null, false, []);

    [Theory]
    [InlineData("EG4090", "eg4090")]
    [InlineData("  EG / 4090  ", "eg-4090")]
    [InlineData("Dév-4090", "dev-4090")]
    [InlineData("opening-abcd", "code-opening-abcd")]
    [InlineData("NEW", "code-new")]
    [InlineData("create", "code-create")]
    [InlineData("", null)]
    [InlineData("---", null)]
    public void OpeningCode_HumanReference_NormalizesSafeAlias(string code, string? expected)
    {
        Assert.Equal(expected, OpeningCode.ToAlias(code));
    }

    [Fact]
    public void OpeningCode_ChangedOrCleared_RetainsReadOnlyAliasesAndImmutableIdentity()
    {
        var opening = Opening.Create(Guid.NewGuid(), DateTimeOffset.UtcNow);
        var identity = opening.Slug;
        opening.Save(opening.ToDraft() with { Code = "EG4090" }, Unlinked);
        opening.Save(opening.ToDraft() with { Code = "EG4091" }, Unlinked);
        opening.Save(opening.ToDraft() with { Code = "EG4090" }, Unlinked);
        Assert.Equal(2, opening.Addresses.Count);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<OpeningAddress>)opening.Addresses).Clear()
        );
        opening.Save(opening.ToDraft() with { Code = "" }, Unlinked);
        Assert.Equal(identity, opening.UrlSlug);
        Assert.Equal(identity, opening.Slug);
        Assert.Equal(["eg4090", "eg4091"], opening.Addresses.Select(x => x.Slug));
    }

    [Theory]
    [InlineData("EG4090\n")]
    [InlineData("EG\t4090")]
    public void OpeningCode_ControlCharacter_RejectsInput(string code)
    {
        var opening = Opening.Create(Guid.NewGuid(), DateTimeOffset.UtcNow);
        var error = Assert.Throws<HiringValidationException>(() =>
            opening.Save(opening.ToDraft() with { Code = code }, Unlinked)
        );
        Assert.Equal("hiring.opening.code-invalid", error.Code);
        Assert.Empty(opening.Addresses);
    }
}
