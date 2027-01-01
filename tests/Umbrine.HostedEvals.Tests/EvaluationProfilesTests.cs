using Microsoft.Extensions.Configuration;
using Umbrine.Testing;

namespace Umbrine.HostedEvalTests;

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
    [InlineData("generate", "13")]
    [InlineData("smoke", "4")]
    [InlineData("regression", "52")]
    [InlineData("compare", "104")]
    [InlineData("calibration", "13")]
    [InlineData("calibration-development", "6")]
    [InlineData("calibration-validation", "7")]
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
        Assert.Equal(
            "gpt-6.1-terra",
            EvaluationProfiles.Create("compare", Configuration()).Settings["BaselineModel"]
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

    [Theory]
    [InlineData("Case", "refine-description,english-scale")]
    [InlineData("Tags", "source-notes")]
    [InlineData("BaselineModel", "gpt-6.1-sol")]
    public void EvaluationProfiles_SelectionOverride_PreservesSelectedMode(string key, string value)
    {
        var profile = EvaluationProfiles.Create(
            "offline",
            Configuration($"Evaluation:{key}", value)
        );
        Assert.Equal(value, profile.Settings[key]);
        Assert.Equal("false", profile.Settings["Live"]);
        Assert.Equal("false", profile.Settings["Judge"]);
    }

    [Fact]
    public void EvaluationProfiles_UnknownProfile_RejectsBeforeExecution()
    {
        Assert.Throws<ArgumentException>(() =>
            EvaluationProfiles.Create("unknown", Configuration())
        );
    }

    [Theory]
    [InlineData("0")]
    [InlineData("201")]
    [InlineData("not-a-number")]
    public void EvaluationProfiles_InvalidBudget_RejectsBeforeExecution(string budget)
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
