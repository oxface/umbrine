# Project excellence practice research

Research date: 18 October 2026. Dated external evidence and candidate implications captured for business discovery; this note selects no Umbrine behavior or release scope. [Project Excellence behavior](02-project-excellence.md) records the current business decisions.

Question: what concrete business patterns could inform later reviews of project security, engineering working practices and AI adoption? This follows the [later-project-process assessment policy](02-behavior.md#later-project-processes).

## External evidence

- **AWS Well-Architected:** architecture teams continually answer a consistent set of questions; independent reviews involve the relevant people and can use diagrams, design notes and unresolved research questions. AWS recommends reviews during early design, before go-live and after significant architectural changes. Findings become issues prioritized in business context; teams update answers as improvements are made. AWS describes a lightweight, blame-free conversation rather than an audit. [AWS: The review process](https://docs.aws.amazon.com/wellarchitected/latest/framework/the-review-process.html).

- **GitLab readiness practice:** the current Platform Readiness Enablement Process (PREP) combines earlier production/operational readiness reviews. Product teams complete relevant questionnaires with documentation, implementation details or tracking issues as evidence. Reviewing infrastructure/platform teams validate completeness and accuracy and provide feedback. Answers develop through early design, experimental/beta and pre-GA stages. The product team addresses feedback; all relevant stakeholders must approve before GA, with no unresolved blocking gaps. This documents a delivery gate as well as an improvement conversation. [GitLab: PREP](https://handbook.gitlab.com/handbook/engineering/infrastructure-platforms/production/prep/).

- **OWASP SAMM guidance for AI-assisted development:** leadership sets acceptable risk, while the organization and its teams retain accountability for generated software. Guidance calls for explicit permitted uses, tools, autonomy, guardrails and verification, backed by a roadmap and feedback. It recommends revisiting strategy when business direction or tool capabilities change and assessing milestones that extend AI use/autonomy. Evidence should show whether guardrails are applied and whether adoption is working; security-defect root causes can inform adjustments. This concerns using AI during development, distinguishable from delivering AI functionality in a product. [OWASP: SAMM Guidance for AI-Assisted Development, Strategy and Metrics](https://owaspsamm.org/docs/guides/ai-assisted-development/#strategy-and-metrics).

## What this establishes and leaves unknown

Across these examples, a repeatable definition or question set is applied to a bounded subject by responsible contributors and reviewers, supported by evidence, revisited at meaningful times and followed by recorded improvement work. That is an inference from the cited examples, not a universal process definition.

The sources demonstrate variations in purpose, actors, applicability and timing: ongoing improvement versus milestone approval; architecture versus feature readiness versus organizational AI policy. They do not quantify prevalence, establish the founder's intended process, or select a formal compliance program for Umbrine.

## Candidate implications, not accepted requirements

Start with one concrete project-review case. Clarify who defines the expectations, who supplies evidence, who reviews it, when it recurs and who owns follow-up. Consider keeping the reusable definition, a dated review and its findings distinguishable, so changing expectations need not erase earlier conclusions. Decide how organizational standards relate to an individual project's review.

Initial business-boundary question: should the first Project excellence process help projects improve through periodic reviews, or should an authorized reviewer be able to withhold a specific delivery milestone until findings are resolved or explicitly accepted?

Only after that answer should concrete behavior, configuration and any relationship to external work tracking be shaped. These findings do not select a generic workflow engine or automatic integrations.
