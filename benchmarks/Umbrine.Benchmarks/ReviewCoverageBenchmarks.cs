using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Exporters.Json;
using Umbrine.Growth.Assistance;
using Umbrine.Growth.Contracts;

namespace Umbrine.Benchmarks;

[MemoryDiagnoser]
[JsonExporterAttribute.Full]
[ShortRunJob]
public class ReviewCoverageBenchmarks
{
    private SkillDraft skill = null!;
    private string selectedLevel = "";

    [Params(3, 8)]
    public int Levels { get; set; }

    [GlobalSetup]
    public void SetUp()
    {
        var levels = Enumerable
            .Range(1, Levels)
            .Select(level => new SkillLevelDraft(
                $"level-{level}",
                $"Level {level}",
                "Demonstrate reliable recovery.",
                [
                    new("practice", "Restore a failed deployment.", null),
                    new("review", "Explain the evidence and recovery tradeoffs.", 2),
                ]
            ))
            .ToArray();
        skill = new("Deployment recovery", "Recover safely from a failure.", "", levels);
        selectedLevel = levels[^1].Key;
        if (ExpandReviewCoverage().Length != Levels * 2)
            throw new InvalidOperationException(
                "The benchmark fixture must include the preceding levels."
            );
    }

    [Benchmark]
    public CoverageRequirement[] ExpandReviewCoverage() =>
        CoverageRules.Expand("deployment-recovery", 1, skill, selectedLevel);
}
