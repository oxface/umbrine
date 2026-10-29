using Microsoft.Extensions.Configuration;

namespace Umbrine.AppHostTests;

public sealed class EvaluationProfilesTests
{
    [Fact]
    public void EvaluationProfiles_Offline_DisablesGenerationAndJudges()
    {
        var profile = EvaluationProfiles.Create("offline", Configuration());
        Assert.Equal("false", profile.Settings["Live"]);
        Assert.Equal("false", profile.Settings["Judge"]);
        Assert.Equal("false", profile.Settings["Calibration"]);
    }

    [Theory]
    [InlineData("generate", "7")]
    [InlineData("smoke", "4")]
    [InlineData("regression", "28")]
    [InlineData("compare", "56")]
    [InlineData("calibration", "8")]
    [InlineData("calibration-development", "4")]
    [InlineData("calibration-validation", "4")]
    public void EvaluationProfiles_NamedRun_HasExplicitCallBudget(string name, string budget)
    {
        Assert.Equal(budget, EvaluationProfiles.Create(name, Configuration()).Settings["MaxCalls"]);
    }

    [Fact]
    public void EvaluationProfiles_DefaultGeneration_UsesAgentModel()
    {
        Assert.Empty(EvaluationProfiles.Create("regression", Configuration()).Settings["Models"]);
        Assert.Equal(
            "gpt-6.1-terra,gpt-6.1-sol",
            EvaluationProfiles.Create("compare", Configuration()).Settings["Models"]
        );
    }

    [Theory]
    [InlineData("Live")]
    [InlineData("Judge")]
    [InlineData("Calibration")]
    public void EvaluationProfiles_ModeOverride_RejectsImplicitPaidExecution(string key)
    {
        Assert.Throws<ArgumentException>(() =>
            EvaluationProfiles.Create("offline", Configuration($"Evaluation:{key}", "true"))
        );
    }

    [Fact]
    public void EvaluationProfiles_CaseOverride_PreservesSelectedMode()
    {
        var profile = EvaluationProfiles.Create(
            "offline",
            Configuration("Evaluation:Case", "english-scale")
        );
        Assert.Equal("english-scale", profile.Settings["Case"]);
        Assert.Equal("false", profile.Settings["Live"]);
    }

    [Fact]
    public void EvaluationProfiles_UnknownProfile_FailsBeforeAppHostCreation()
    {
        Assert.Throws<ArgumentException>(() =>
            EvaluationProfiles.Create("unknown", Configuration())
        );
    }

    [Theory]
    [InlineData("0")]
    [InlineData("101")]
    [InlineData("not-a-number")]
    public void EvaluationProfiles_InvalidBudget_FailsBeforeAppHostCreation(string budget)
    {
        Assert.Throws<ArgumentException>(() =>
            EvaluationProfiles.Create("smoke", Configuration("Evaluation:MaxCalls", budget))
        );
    }

    private static IConfiguration Configuration(string? key = null, string? value = null) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(
                key is null ? [] : new Dictionary<string, string?> { [key] = value }
            )
            .Build();
}
