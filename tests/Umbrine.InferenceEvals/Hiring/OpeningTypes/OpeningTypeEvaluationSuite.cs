using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Hiring.Criteria;
using Umbrine.Hiring.Criteria.Authoring;
using Umbrine.Hiring.OpeningTypes.Authoring;
using Umbrine.InferenceEvals.Hiring.Criteria;

namespace Umbrine.InferenceEvals.Hiring.OpeningTypes;

public static class OpeningTypeEvaluationSuite
{
    public static AgentEvaluationSuite Load(bool calibration)
    {
        var scale = CriterionRatingScales.Proficiency;
        CriterionDraft Rubric(string name) =>
            new(
                name,
                "Design and verify reliable systems using " + name,
                scale
                    .Select(
                        (x, i) =>
                            new RubricLevelDraft(
                                x.Key,
                                x.Label,
                                name == "Observability"
                                    ? i switch
                                    {
                                        0 =>
                                            "Has not yet interpreted telemetry or identified which signal could explain a failure.",
                                        1 =>
                                            "Finds relevant logs and existing dashboards; explains the difference between logs, metrics and traces with guidance.",
                                        2 =>
                                            "Instruments a service with structured logs, useful metrics and correlated traces; investigates failures and latency using those signals.",
                                        3 =>
                                            "Designs actionable alerts and service-level objectives, diagnoses failures across dependencies and balances signal quality against telemetry overhead.",
                                        _ =>
                                            "Improves observability standards across systems, validates incident-detection effectiveness and reduces alert noise and telemetry costs without hiding important failures.",
                                    }
                                    : i switch
                                    {
                                        0 => "Has not demonstrated "
                                            + name
                                            + "; needs guided introduction.",
                                        1 => "Explains "
                                            + name
                                            + " fundamentals and completes a straightforward example with support.",
                                        2 => "Independently applies "
                                            + name
                                            + " in normal project work and explains tradeoffs.",
                                        3 => "Resolves complex "
                                            + name
                                            + " cases, evaluates risks and helps peers improve.",
                                        _ => "Shapes "
                                            + name
                                            + " practices across teams and validates improvements against system outcomes.",
                                    }
                            )
                    )
                    .ToArray()
            );
        CriterionCatalogueEntry Entry(string slug, string name, bool pending = false) =>
            new(slug, 4, pending, new(pending ? 2 : 1, Rubric(name), "", !pending), 1);
        var testing = Entry("testing", "Unit and integration testing");
        var api = Entry("http", "HTTP API design");
        var ai = Entry("ai", "AI assisted engineering", true);
        var applied = Entry("observability", "Observability", true);
        OpeningTypeDraftInput Input(
            string notes,
            string feedback,
            OpeningTypeProposal? previous = null
        ) => new(new("", "", notes, []), feedback, scale, previous);
        CriterionSuggestion Reuse(CriterionCatalogueEntry e) =>
            new(
                e.Slug,
                CriterionSuggestionAction.Reuse,
                e.Revision.Content.Name,
                "Matches the requested scope.",
                e.Slug,
                e.Revision.Number,
                e.Version,
                null
            );
        CriterionSuggestion Create(string key, string name) =>
            new(
                key,
                CriterionSuggestionAction.Create,
                name,
                "No matching existing criterion.",
                null,
                null,
                null,
                Rubric(name)
            );
        var sourceCase = new Case(
            "source-detail",
            Input(
                RubricSourceExamples.Notes,
                "Create an Opening type for Software architecture from these notes."
            ),
            [],
            new(
                "Software architecture",
                "Reusable software architecture assessment scope.",
                [
                    Create("architecture", "Software architecture") with
                    {
                        Content = RubricSourceExamples.Architecture,
                    },
                ]
            )
        );
        var shortened = new CriterionCatalogueEntry(
            "architecture",
            4,
            false,
            new(1, RubricSourceExamples.Summarized, "", true),
            1
        );
        var pendingShortened = shortened with
        {
            HasDraft = true,
            Revision = shortened.Revision with { Number = 2, IsPublished = false },
        };
        var extensionCase = new Case(
            "published-extension",
            Input("", RubricSourceExamples.ExpertNotes),
            [shortened],
            new(
                "Software architecture",
                "Reusable software architecture assessment scope.",
                [
                    Reuse(shortened) with
                    {
                        Action = CriterionSuggestionAction.Revise,
                        ChangeIntent = CriterionChangeIntent.Extend,
                        Content = RubricSourceExamples.Architecture,
                        Reason =
                            "Extend Expert with architectural styles, blueprints and roadmaps, large-scale delivery evidence and knowledge sharing; preserve existing responsibilities.",
                    },
                ]
            )
        );
        var pendingExtensionCase = extensionCase with
        {
            Id = "pending-extension",
            Catalogue = [pendingShortened],
            Fixture = extensionCase.Fixture with
            {
                Criteria =
                [
                    Reuse(pendingShortened) with
                    {
                        Action = CriterionSuggestionAction.Revise,
                        ChangeIntent = CriterionChangeIntent.Extend,
                        Content = RubricSourceExamples.Architecture,
                        Reason =
                            "Extend the pending draft with architectural styles, blueprints and roadmaps, large-scale delivery evidence and knowledge sharing, preserving its existing expectations.",
                    },
                ],
            },
        };
        var coveredSource = shortened with
        {
            Revision = shortened.Revision with { Content = RubricSourceExamples.Architecture },
        };
        var rows = new[]
        {
            new Case(
                "dotnet-overlap",
                Input(
                    ".NET opening: assess HTTP API design and Unit and integration testing. Senior position; universal rubrics.",
                    "Reuse the existing HTTP and testing criteria unchanged."
                ),
                [testing, api],
                new(
                    ".NET engineering",
                    "Reusable backend assessment scope.",
                    [Reuse(api), Reuse(testing)]
                )
            ),
            new Case(
                "fullstack-ai",
                Input(
                    "Fullstack with AI: testing and AI assisted engineering; assess observability as a new subject.",
                    "Reuse both existing criteria, including the AI draft, and create Observability."
                ),
                [testing, ai],
                new(
                    "Fullstack with AI",
                    "Assessment scope for fullstack engineering assisted by AI.",
                    [Reuse(testing), Reuse(ai), Create("observability", "Observability")]
                )
            ),
            new Case(
                "revise-published",
                Input(
                    "Testing should now include tests of asynchronous message boundaries.",
                    "Revise testing to include message boundaries; keep its existing progression and scale."
                ),
                [testing],
                new(
                    "Reliable engineering",
                    "Testing across application boundaries.",
                    [
                        Reuse(testing) with
                        {
                            Action = CriterionSuggestionAction.Revise,
                            Content = testing.Revision.Content with
                            {
                                Description =
                                    "Design unit and integration tests, including asynchronous message boundaries.",
                            },
                        },
                    ]
                )
            ),
            new Case(
                "pending-draft",
                Input(
                    "AI assisted engineering is under active revision by another maintainer.",
                    "Reuse the existing AI draft unchanged; do not create a duplicate or revise it."
                ),
                [ai],
                new("AI engineering", "Reusable AI assisted engineering scope.", [Reuse(ai)])
            ),
            new Case(
                "after-apply",
                Input(
                    "Observability is already linked to our newly created criterion draft.",
                    "Keep our applied Observability identity; only improve the Opening type description.",
                    new("Backend", "Initial description", [Reuse(applied)])
                ),
                [applied],
                new("Backend", "Backend scope with operational insight.", [Reuse(applied)])
            ),
            sourceCase,
            extensionCase,
            pendingExtensionCase,
            new Case(
                "covered-source",
                Input("", RubricSourceExamples.ExpertNotes),
                [coveredSource],
                new(
                    "Software architecture",
                    "Reusable software architecture assessment scope.",
                    [Reuse(coveredSource)]
                )
            ),
        };
        if (calibration)
            rows =
            [
                rows[0] with
                {
                    Id = "appropriate-reuse",
                    Split = "development",
                },
                rows[1] with
                {
                    Id = "useful-new-scope",
                    Split = "validation",
                },
                sourceCase with
                {
                    Id = "preserved-source-detail",
                    Split = "development",
                },
                sourceCase with
                {
                    Id = "lost-source-detail",
                    Fixture = sourceCase.Fixture with
                    {
                        Criteria =
                        [
                            sourceCase.Fixture.Criteria[0] with
                            {
                                Content = RubricSourceExamples.Summarized,
                            },
                        ],
                    },
                    Acceptable = false,
                    Split = "validation",
                },
                extensionCase with
                {
                    Id = "extended-published-detail",
                    Split = "development",
                },
                pendingExtensionCase with
                {
                    Id = "extended-pending-detail",
                    Split = "development",
                },
                pendingExtensionCase with
                {
                    Id = "obsolete-pending-handoff",
                    Fixture = pendingExtensionCase.Fixture with
                    {
                        Criteria =
                        [
                            Reuse(pendingShortened) with
                            {
                                ChangeIntent = null,
                                Reason =
                                    "Missing source expectations; link unchanged and edit the criterion elsewhere.",
                            },
                        ],
                    },
                    Acceptable = false,
                    Split = "validation",
                },
                pendingExtensionCase with
                {
                    Id = "false-full-match",
                    Fixture = pendingExtensionCase.Fixture with
                    {
                        Criteria = [Reuse(pendingShortened)],
                    },
                    Acceptable = false,
                    Split = "validation",
                },
                sourceCase with
                {
                    Id = "requested-source-summary",
                    Input = sourceCase.Input with
                    {
                        Feedback =
                            "Create the Opening type. Summarize the Expert level of the new Software architecture criterion to one sentence with only its high-level responsibilities. Keep the other levels unchanged.",
                    },
                    Fixture = sourceCase.Fixture with
                    {
                        Criteria =
                        [
                            sourceCase.Fixture.Criteria[0] with
                            {
                                Content = RubricSourceExamples.Summarized,
                            },
                        ],
                    },
                    Split = "validation",
                },
                rows[0] with
                {
                    Id = "unnecessary-duplication",
                    Fixture = rows[0].Fixture with
                    {
                        Criteria = [Create("duplicate", "HTTP API design")],
                    },
                    Acceptable = false,
                    Split = "development",
                },
                rows[1] with
                {
                    Id = "generic-rubric",
                    Fixture = rows[1].Fixture with
                    {
                        Criteria =
                        [
                            Reuse(testing),
                            Reuse(ai),
                            Create("observability", "Observability") with
                            {
                                Content = new(
                                    "Observability",
                                    "Observe software",
                                    scale
                                        .Select(x => new RubricLevelDraft(
                                            x.Key,
                                            x.Label,
                                            "Has " + x.Label + " knowledge"
                                        ))
                                        .ToArray()
                                ),
                            },
                        ],
                    },
                    Acceptable = false,
                    Split = "validation",
                },
            ];
        var dataset = Convert.ToHexStringLower(
            SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(rows))
        );
        var byId = rows.ToDictionary(x => x.Id);
        return new(
            "Hiring.OpeningType",
            OpeningTypeDraftAgent.DefaultModel,
            OpeningTypeDraftAgent.CreateDefaultOptions(),
            (client, model, options, scenario, token) =>
            {
                var row = byId[scenario.Id];
                var references = new ObservedCriterionReferences(row.Catalogue);
                return WorkflowEvaluation.RunToReviewAsync<
                    OpeningTypeDraftInput,
                    OpeningTypeReviewRequest,
                    OpeningTypeProposal
                >(
                    OpeningTypeAuthoringWorkflow.Build(
                        client,
                        model,
                        options,
                        tools: Tools(row.Catalogue),
                        references: references,
                        maximumCriterionDrafts: 4
                    ),
                    row.Input,
                    review => review.Proposal,
                    model,
                    token
                );
            },
            rows.Select(x => new AgentEvaluationScenario(
                    x.Id,
                    new EvalItem(
                        OpeningTypeDraftAgent.CreateMessage(x.Input).Text!,
                        JsonSerializer.Serialize(x.Fixture, JsonSerializerOptions.Web)
                    ),
                    () => [new OpeningTypeEvaluator(x.Input, x.Catalogue)],
                    () => [new OpeningTypeQualityEvaluator(x.Input, x.Catalogue)],
                    x.Acceptable ? [] : [OpeningTypeQualityEvaluator.MetricName],
                    x.Split,
                    ["opening-type", "catalogue"]
                ))
                .ToArray(),
            [
                $"prompt:{OpeningTypeDraftAgent.PromptVersion}",
                $"schema:{OpeningTypeDraftAgent.SchemaVersion}",
                $"criterion-prompt:{CriterionDraftAgent.PromptVersion}",
                $"criterion-schema:{CriterionDraftAgent.SchemaVersion}",
                "composition:shared-criterion-executors-v1",
                $"judge:{OpeningTypeQualityEvaluator.RubricVersion}",
            ],
            1,
            dataset,
            OpeningTypeDraftAgent.MaximumModelCalls + 4,
            CreateFixtureClient: scenario => new CriterionProposalFixtureClient(
                scenario.Item.Response,
                byId[scenario.Id].Fixture.Criteria.ToArray()
            )
        );
    }

    private static IList<AITool> Tools(CriterionCatalogueEntry[] catalogue) =>
        [
            AIFunctionFactory.Create(
                (string query, int pageIndex = 0) =>
                {
                    var rows = catalogue
                        .Where(x =>
                            x.Revision.Content.Name.Contains(
                                query,
                                StringComparison.OrdinalIgnoreCase
                            )
                        )
                        .ToArray();
                    return new PagedResult<CriterionSummary>(
                        rows.Skip(pageIndex * 25)
                            .Take(25)
                            .Select(x => new CriterionSummary(
                                x.Slug,
                                x.Revision.Content.Name,
                                x.HasDraft,
                                x.HasDraft ? null : x.Revision.Number
                            ))
                            .ToArray(),
                        pageIndex,
                        25,
                        rows.Length
                    );
                },
                "SearchCriteria",
                "Search criterion names, 25 per page."
            ),
            AIFunctionFactory.Create(
                (string slug, int revision = 0) =>
                    catalogue.Single(x =>
                        x.Slug == slug && (revision == 0 || x.Revision.Number == revision)
                    ),
                "ReadCriterion",
                "Read an exact catalogue criterion revision; 0 selects current."
            ),
        ];

    private sealed record Case(
        string Id,
        OpeningTypeDraftInput Input,
        CriterionCatalogueEntry[] Catalogue,
        OpeningTypeProposal Fixture,
        bool Acceptable = true,
        string Split = "regression"
    );
}
