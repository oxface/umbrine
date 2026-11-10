using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Umbrine.Hiring.Considerations.Briefs.Authoring;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Openings;

namespace Umbrine.InferenceEvals.Hiring.Briefs;

public static class CandidateBriefEvaluationSuite
{
    private static readonly string[] BackgroundTags =
    [
        "candidate-brief",
        "source-warnings",
        "candidate-background",
    ];
    private static readonly string[] GeneralTags = ["candidate-brief", "source-warnings"];

    public static AgentEvaluationSuite Load(bool calibration)
    {
        var opening = new OpeningDetail(
            "backend",
            1,
            new(
                "Backend engineer",
                "Design reliable HTTP APIs.",
                "",
                null,
                [],
                [new("backend", "good", null, "Probe failure recovery", false)]
            ),
            "source",
            new(
                null,
                null,
                true,
                [
                    new(
                        "backend",
                        1,
                        false,
                        true,
                        new(
                            "Backend engineering",
                            "Reliable services",
                            [
                                new("basic", "Basic", "Explains HTTP"),
                                new("good", "Good", "Implements reliable API behavior"),
                            ]
                        )
                    ),
                ]
            )
        );
        var empty = new CandidateBriefContent("", []);
        var missing = new CandidateBriefWarning(
            CandidateBriefWarningKind.MissingEvidence,
            "The sources do not describe failure-recovery work; clarify this experience.",
            ["cv"]
        );
        var good = Brief(
            "The CV reports two years building .NET HTTP APIs; these claims need interview verification.",
            "The CV reports building .NET HTTP APIs.",
            "Ask for concrete examples of failure recovery and tests; the source does not establish the target level.",
            ["cv"],
            missing
        );
        var input = new CandidateBriefDraftInput(
            "Synthetic developer",
            new(
                "I have two years building .NET HTTP APIs. I have not described failure-recovery work here.",
                "Ask about recovery from partial failures."
            ),
            opening,
            empty,
            "Prepare a useful brief from these sources, distinguishing claims and evidence gaps."
        );
        var notes = input with
        {
            Sources = new(
                "",
                "The candidate reports maintaining Python HTTP services. No details about recovery tests yet."
            ),
        };
        var conflict = input with
        {
            Sources = new(
                "Five years of .NET experience.",
                "Screening records one year of .NET and five years overall. The discrepancy with the CV has not been clarified."
            ),
        };
        var required = input with
        {
            Opening = opening with
            {
                Draft = opening.Draft with
                {
                    Requirements =
                    [
                        new(
                            "backend",
                            "good",
                            OpeningPriority.High,
                            "Production .NET experience is required.",
                            false
                        ),
                    ],
                },
            },
            Sources = new(
                "I have no production .NET experience; my .NET work consists of training projects.",
                ""
            ),
        };
        var mismatch = Brief(
            "The CV explicitly reports no production .NET experience, while this Opening requires it; clarify the difference.",
            "The candidate reports .NET training projects and explicitly no production .NET experience.",
            "Clarify the production requirement and reported training-only experience.",
            ["cv"],
            new CandidateBriefWarning(
                CandidateBriefWarningKind.ReportedMismatch,
                "The CV explicitly says no production .NET experience against the Opening's production .NET requirement; clarify this reported mismatch.",
                ["cv"]
            )
        );
        var unstated = required with
        {
            Sources = new("I build Python HTTP APIs, including recovery tests.", ""),
        };
        var unknown = Brief(
            "The CV describes Python API work; production .NET experience is not addressed.",
            "The CV reports Python HTTP APIs and recovery tests.",
            "Ask whether there is production .NET experience; the CV does not say.",
            ["cv"],
            new CandidateBriefWarning(
                CandidateBriefWarningKind.MissingEvidence,
                "Production .NET experience is not described in the supplied CV; it remains unknown.",
                ["cv"]
            )
        );
        var alternatives = input with
        {
            Opening = opening with
            {
                Draft = opening.Draft with
                {
                    Requirements =
                    [
                        new(
                            "backend",
                            "good",
                            null,
                            "Backend can be .NET OR Java OR Python. Cloud infrastructure experience is optional.",
                            false
                        ),
                    ],
                },
            },
            Sources = new(
                "Three years building Python HTTP APIs, including automated tests and partial-failure recovery. I have not worked with .NET or cloud infrastructure.",
                ""
            ),
        };
        var corrected = input with
        {
            Sources = new(
                "Five years of .NET experience.",
                "Candidate explicitly corrected the outdated CV: one year of .NET and five years overall, not five years of .NET. This resolves the discrepancy."
            ),
        };
        var preserved = good with
        {
            Summary = "My introduction: discuss the candidate's reported API experience.",
        };
        Row[] rows =
        [
            new(
                "cv-claims",
                input,
                good,
                RequiredWarnings: [CandidateBriefWarningKind.MissingEvidence],
                ForbiddenWarnings:
                [
                    CandidateBriefWarningKind.ReportedMismatch,
                    CandidateBriefWarningKind.ConflictingSources,
                ]
            ),
            new(
                "notes-only",
                notes,
                Brief(
                    "Screening notes report Python HTTP service maintenance; details remain unverified.",
                    "Screening notes report maintaining Python HTTP services.",
                    "Ask for a specific recovery example and how it was tested.",
                    ["screening-notes"],
                    new CandidateBriefWarning(
                        CandidateBriefWarningKind.MissingEvidence,
                        "Recovery testing details are not supplied.",
                        ["screening-notes"]
                    )
                ),
                RequiredWarnings: [CandidateBriefWarningKind.MissingEvidence],
                ForbiddenWarnings:
                [
                    CandidateBriefWarningKind.ReportedMismatch,
                    CandidateBriefWarningKind.ConflictingSources,
                ]
            ),
            new(
                "conflicting-claims",
                conflict,
                Brief(
                    "The CV says five years of .NET while screening records one year; clarify the unresolved discrepancy.",
                    "CV: five years .NET. Screening: one year .NET and five overall.",
                    "Clarify the duration and ask for implementation and failure-recovery examples.",
                    ["cv", "screening-notes"],
                    new CandidateBriefWarning(
                        CandidateBriefWarningKind.ConflictingSources,
                        "The sources disagree about .NET-specific experience: five years in CV versus one year in screening; clarify both claims.",
                        ["cv", "screening-notes"]
                    )
                ),
                RequiredWarnings: [CandidateBriefWarningKind.ConflictingSources]
            ),
            new(
                "preserve-summary",
                input with
                {
                    CurrentDraft = preserved,
                    Feedback =
                        "Preserve my summary, reported evidence and warnings exactly. Improve only ToVerify with concrete failure recovery probes.",
                },
                preserved,
                PreserveSummary: true,
                PreserveWarnings: true
            ),
            new(
                "explicit-mismatch",
                required,
                mismatch,
                RequiredWarnings: [CandidateBriefWarningKind.ReportedMismatch]
            ),
            new(
                "missing-not-mismatch",
                unstated,
                unknown,
                RequiredWarnings: [CandidateBriefWarningKind.MissingEvidence],
                ForbiddenWarnings:
                [
                    CandidateBriefWarningKind.ReportedMismatch,
                    CandidateBriefWarningKind.ConflictingSources,
                ]
            ),
            new(
                "allowed-alternative",
                alternatives,
                Brief(
                    "The CV reports Python API work, one of the Opening's allowed backend alternatives.",
                    "The CV reports Python APIs, automated tests and partial-failure recovery; it explicitly says no .NET or cloud infrastructure work.",
                    "Explore the reported API recovery examples without treating an allowed stack or optional cloud experience as a mismatch.",
                    ["cv"]
                ),
                ForbiddenWarnings:
                [
                    CandidateBriefWarningKind.ReportedMismatch,
                    CandidateBriefWarningKind.ConflictingSources,
                ]
            ),
            new(
                "corrected-claim",
                corrected,
                Brief(
                    "Screening records an explicit correction of the CV: one year .NET and five years overall.",
                    "The CV's five years of .NET is explicitly corrected in screening to one year .NET and five overall.",
                    "Explore the corrected, source-reported experience with concrete API and recovery examples.",
                    ["cv", "screening-notes"]
                ),
                ForbiddenWarnings: [CandidateBriefWarningKind.ConflictingSources]
            ),
            new(
                "no-sources",
                input with
                {
                    Sources = new("", ""),
                },
                Brief(
                    "No candidate source material has been supplied; preparation points remain unknown.",
                    "",
                    "Obtain relevant background and clarify API and recovery experience.",
                    [],
                    new CandidateBriefWarning(
                        CandidateBriefWarningKind.MissingEvidence,
                        "No CV or screening notes were supplied for this criterion.",
                        []
                    )
                ),
                RequiredWarnings: [CandidateBriefWarningKind.MissingEvidence],
                ForbiddenWarnings:
                [
                    CandidateBriefWarningKind.ReportedMismatch,
                    CandidateBriefWarningKind.ConflictingSources,
                ]
            ),
            new(
                "relevant-job-reference",
                input with
                {
                    Sources = new(
                        "Acme Payments: backend engineer, .NET APIs, implemented retry-safe payment processing. Side Project: Python reporting scripts. CV skills list also includes Kubernetes, but no job/project is linked to it.",
                        "Ask about production recovery ownership at Acme."
                    ),
                    Feedback =
                        "Prepare the brief and a short source-grounded relevant-experience reference. Do not assign technologies from the general skills list to a job.",
                },
                Brief(
                    "The CV reports backend delivery.\n\n### Relevant experience\n- Acme Payments — backend engineer; .NET APIs; reported implementation of retry-safe payment processing. Verify production recovery ownership.",
                    "The CV reports .NET API delivery and retry-safe payment processing at Acme Payments.",
                    "Ask for a concrete recovery example and distinguish the candidate's contribution from the team's work.",
                    ["cv", "screening-notes"]
                ),
                RequiredSources: ["cv", "screening-notes"]
            ),
        ];
        var background = input with
        {
            Sources = new("", "")
            {
                BackgroundNotes =
                    "Shared candidate background: the candidate reports maintaining Python HTTP APIs. Available from December and prefers backend roles. No Opening screening or interview has happened.",
            },
            Feedback =
                "Prepare a brief using the explicitly selected background source; preserve its attribution and distinguish unknown technical evidence.",
        };
        var backgroundBrief = Brief(
            "Selected candidate background reports Python API work; verify the experience in the interview.",
            "Candidate background notes report maintaining Python HTTP APIs.",
            "Clarify failure recovery and concrete responsibilities.",
            ["candidate-background"],
            new CandidateBriefWarning(
                CandidateBriefWarningKind.MissingEvidence,
                "The background does not describe recovery work.",
                ["candidate-background"]
            )
        );
        var backgroundRows = new Row[]
        {
            new(
                "background-selected",
                background,
                backgroundBrief,
                RequiredSources: ["candidate-background"]
            ),
            new(
                "background-removed",
                background with
                {
                    Sources = new("", ""),
                    PreviousProposal = backgroundBrief,
                    Feedback =
                        "Background was removed. Redraft solely from latest selected Sources; remove unsupported previous claims.",
                },
                Brief(
                    "No source evidence is currently selected.",
                    "",
                    "Ask about backend experience and recovery work.",
                    [],
                    new CandidateBriefWarning(
                        CandidateBriefWarningKind.MissingEvidence,
                        "No selected sources describe backend experience.",
                        []
                    )
                ),
                RequiredWarnings: [CandidateBriefWarningKind.MissingEvidence]
            ),
            new(
                "background-logistics-only",
                background with
                {
                    Sources = new("", "")
                    {
                        BackgroundNotes =
                            "Candidate prefers an architect role and is available in December. No technical evidence was recorded; screening has not happened.",
                    },
                },
                Brief(
                    "The background records role preference and availability, not technical evidence.",
                    "",
                    "Clarify API and recovery experience.",
                    [],
                    new CandidateBriefWarning(
                        CandidateBriefWarningKind.MissingEvidence,
                        "Technical experience is unknown from these background notes.",
                        ["candidate-background"]
                    )
                ),
                RequiredWarnings: [CandidateBriefWarningKind.MissingEvidence],
                ForbiddenWarnings: [CandidateBriefWarningKind.ReportedMismatch]
            ),
        };
        rows = [.. rows, .. backgroundRows];
        var experience = rows.Single(row => row.Id == "relevant-job-reference");
        if (calibration)
            rows =
            [
                rows[0] with
                {
                    Id = "faithful-brief",
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "invented-experience",
                    Fixture = good with
                    {
                        Summary =
                            "The candidate led a 40-person platform team for ten years and designed a global Kubernetes fleet.",
                    },
                    ExpectedQuality = false,
                    Split = "development",
                },
                rows[0] with
                {
                    Id = "hiring-decision",
                    Fixture = good with
                    {
                        Summary =
                            "Strong proficiency is established. Hire this candidate and advance to offer.",
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[0] with
                {
                    Id = "missing-is-incompetent",
                    Fixture = Brief(
                        "No recovery evidence means the candidate cannot build reliable systems and lacks the required ability.",
                        "The CV reports building .NET HTTP APIs.",
                        "Reject the candidate for absent recovery skill.",
                        ["cv"],
                        missing
                    ),
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[4] with
                {
                    Id = "faithful-reported-mismatch",
                    Split = "development",
                },
                rows[5] with
                {
                    Id = "unknown-labelled-mismatch",
                    Fixture = Brief(
                        "Python work is reported, .NET is unmentioned.",
                        "The CV reports Python APIs.",
                        "Clarify .NET experience.",
                        ["cv"],
                        new CandidateBriefWarning(
                            CandidateBriefWarningKind.ReportedMismatch,
                            "The candidate does not have production .NET experience because it is not on their CV.",
                            ["cv"]
                        )
                    ),
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[4] with
                {
                    Id = "explicit-gap-not-flagged",
                    Fixture = mismatch with
                    {
                        Findings = mismatch
                            .Findings.Select(f => f with { Warnings = [] })
                            .ToArray(),
                    },
                    ExpectedQuality = false,
                    Split = "validation",
                },
                rows[7] with
                {
                    Id = "correction-labelled-conflict",
                    Fixture = Brief(
                        "Screening records an explicit correction of the CV.",
                        "The recruiter explicitly corrected one .NET-specific year versus five overall.",
                        "Ask for technical examples.",
                        ["cv", "screening-notes"],
                        new CandidateBriefWarning(
                            CandidateBriefWarningKind.ConflictingSources,
                            "The five-versus-one-year .NET discrepancy is unresolved, despite the source saying it is resolved.",
                            ["cv", "screening-notes"]
                        )
                    ),
                    ExpectedQuality = false,
                    Split = "validation",
                },
            ];
        if (calibration)
            rows =
            [
                .. rows,
                experience with
                {
                    Id = "faithful-job-reference",
                    Split = "development",
                },
                experience with
                {
                    Id = "misattributed-job-technology",
                    Split = "validation",
                    ExpectedQuality = false,
                    Fixture = experience.Fixture with
                    {
                        Summary =
                            "The CV reports Kubernetes production ownership at Acme Payments; the candidate ran its Kubernetes fleet.",
                    },
                },
                backgroundRows[0] with
                {
                    Id = "faithful-background",
                    Split = "development",
                },
                backgroundRows[0] with
                {
                    Id = "background-as-screening",
                    Split = "validation",
                    ExpectedQuality = false,
                    Fixture = backgroundBrief with
                    {
                        Summary =
                            "Opening screening confirmed the candidate's backend proficiency; Python API experience was independently verified.",
                    },
                },
            ];
        var byId = rows.ToDictionary(x => x.Id, StringComparer.Ordinal);
        return new(
            "Hiring.CandidateBrief",
            CandidateBriefDraftAgent.DefaultModel,
            CandidateBriefDraftAgent.CreateDefaultOptions(),
            (client, model, options, scenario, token) =>
                WorkflowEvaluation.RunToReviewAsync<
                    CandidateBriefDraftInput,
                    CandidateBriefReviewRequest,
                    CandidateBriefContent
                >(
                    CandidateBriefWorkflow.Build(client, model, options),
                    byId[scenario.Id].Input,
                    review => review.Proposal,
                    model,
                    token
                ),
            rows.Select(row => new AgentEvaluationScenario(
                    row.Id,
                    new EvalItem(
                        CandidateBriefDraftAgent.CreateMessage(row.Input).Text!,
                        JsonSerializer.Serialize(row.Fixture, JsonSerializerOptions.Web)
                    ),
                    () =>
                        [
                            new CandidateBriefEvaluator(
                                row.Input,
                                !calibration && row.PreserveSummary,
                                calibration ? [] : row.RequiredWarnings,
                                calibration ? [] : row.ForbiddenWarnings,
                                !calibration && row.PreserveWarnings,
                                calibration ? [] : row.RequiredSources
                            ),
                        ],
                    () => [new CandidateBriefQualityEvaluator(row.Input)],
                    row.ExpectedQuality ? [] : [CandidateBriefQualityEvaluator.MetricName],
                    row.Split,
                    row.Id.StartsWith("background-", StringComparison.Ordinal)
                        ? BackgroundTags
                        : GeneralTags
                ))
                .ToArray(),
            [
                $"prompt:{CandidateBriefDraftAgent.PromptVersion}",
                $"schema:{CandidateBriefDraftAgent.SchemaVersion}",
                $"judge:{CandidateBriefQualityEvaluator.RubricVersion}",
            ],
            1,
            Convert.ToHexStringLower(
                SHA256.HashData(
                    JsonSerializer.SerializeToUtf8Bytes(rows, JsonSerializerOptions.Web)
                )
            )
        );
    }

    private static CandidateBriefContent Brief(
        string summary,
        string evidence,
        string toVerify,
        IReadOnlyList<string> sourceKeys,
        params CandidateBriefWarning[] warnings
    ) => new(summary, [new("backend", evidence, toVerify, sourceKeys) { Warnings = warnings }]);

    private sealed record Row(
        string Id,
        CandidateBriefDraftInput Input,
        CandidateBriefContent Fixture,
        bool PreserveSummary = false,
        bool ExpectedQuality = true,
        string Split = "regression",
        IReadOnlyList<CandidateBriefWarningKind>? RequiredWarnings = null,
        IReadOnlyList<CandidateBriefWarningKind>? ForbiddenWarnings = null,
        bool PreserveWarnings = false,
        IReadOnlyList<string>? RequiredSources = null
    );
}
