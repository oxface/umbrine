# Interview worksheet review

Recorded 10 November 2026. This is a design review, not a delivered capability or a change to
assessment policy. Evidence is the privately supplied filled interview worksheet, the retained
7 November estimate-correction snapshot, and a bounded read-only inspection of the organization's
current library/session on 10 November after diagnosing local startup. The current library has
thirty-four records, including an empty draft; its retained session selects six material items.
Candidate identity, answers and employer details are intentionally omitted from this document.
No source material was sent to an inference provider.

## What the worksheet demonstrates

The worksheet uses short openers, then conditional depth probes. It starts from reported work,
checks personal ownership and mechanisms, and falls back to a neutral scenario when the candidate
cannot supply a suitable example. Strong/weak/blank branches guide the interviewer; they are
neither a mandatory sequence nor automatic scores. Some questions contribute evidence to another
criterion without moving to a different section.

Candidate-specific project reminders, transitions, fixed/core questions, optional probes and a
brief calibration block make the interview coherent. Notes are written immediately beside the
question. Empty slots alone cannot establish whether something was skipped or discussed without
notes. The worksheet contains no measured per-question durations: timing below is an estimate,
not a conclusion about how long this interview actually took.

It contains seventeen core-labelled prompts (one conditional on an earlier answer), ten optional
prompts, a five-question blitz block and one spare-time extra. They cannot all receive the same
depth in an hour. A rough core-only allocation might be five to seven minutes for ownership,
eight to twelve for AI-assisted work including its five-minute review sample, eight to twelve for
product AI/testing, four to six for security, five to eight for frontend and six to nine for backend.
Adding the stated five-minute blitz and ten minutes for candidate questions gives roughly fifty-one
to sixty-nine minutes, before additional transitions or optional depth. This illustrates a trade-off
to expose during preparation, not a calibrated replacement for the source worksheet's budgets.

## Comparison with the retained library

| Library material | Worksheet approach | Implication |
| --- | --- | --- |
| Reliable message processing, estimated nine minutes | A short crash-before-ack opener, followed by a dead-letter/operations probe | The broad item is useful for depth; it is too large to treat as one brief calibration question. |
| Working with an LLM; Build an evaluation set | Begin with one personally shipped model feature, then check failure handling and prompt/model regression separately | Reusable scenarios need an experience-led preparation layer; generic design knowledge alone does not establish shipped ownership. |
| Evaluating an AI development workflow; Repository instructions and automation | Walk through an actual change, then distinguish personal habits from adopted team practice | Current prompts cover related subjects but need shorter openers and a deliberate progression. |
| .NET code review, estimated twenty-five minutes | A five-minute review sample inside a conversation | These are different scopes: triage a few risks versus prioritize fixes, sketch changes and design tests. Do not silently turn a full exercise into a five-minute promise. |
| Broad testing and incident scenarios | Connect the next probe to the same feature/incident, ask situational judgment separately | Selection by criterion and summed minutes cannot guarantee a coherent conversation. |

Much of the subject coverage exists. The mismatch is partly authored question granularity and
partly preparation: most retained prompts ask several things at once, whereas the worksheet
lets the interviewer choose the next probe from the answer. Changing estimates alone would not
close that gap. Some narrowly targeted frontend/ownership probes would still need explicit
library authoring rather than being invented by the preparation assistant.

The current retained plan uses eight sections totalling ninety minutes; its timing is not directly
comparable to the worksheet's technical hour. The ten-minute frontend section has no selected
material. Three named frontend questions exist in the current library, but existence alone does
not establish publication, interviewer eligibility or suitability for the worksheet's probes.
Those must be checked before classifying the omission as a selection failure.

The saved preparation also calls a thirteen-minute selection within a sixteen-minute section a
three-minute "shortfall." Unused budget can be intentional room for follow-ups and transitions;
it is not itself missing assessment coverage. Separate insufficient eligible library material,
uncovered assessment intent, uncertainty about duration and ordinary spare time. Do not generate
more questions simply to fill every minute.

## Proposed direction

Keep the existing separation of reusable library, Opening blueprint, candidate preparation and
private interview evidence. The [assessment design](02-assessment.md#interview-method-and-personal-style)
already allows conversational methods; the implementation has not yet delivered that capability.

The subsequent [conversational preparation increment](03-conversational-preparation-implementation.md)
records the delivered method settings, authoring guidance, per-use discussion guides and scoped
budgets. The recommendations below retain the review's original reasoning; asked/skipped markers
remain future scope.

1. Author reusable material with one clear opener, conditional follow-ups, concrete positive and
   negative evidence cues and a realistic base duration. Preserve substantive exercises for
   interviews that budget for them. A concise opener might need one to three minutes; deeper
   discussion commonly needs several more. These remain estimates, not fixed scoring bands.
2. Let preparation aim selected material at relevant reported work, explain the transition and
   offer an experience-led entry with a scenario fallback. Keep shared question text unchanged.
   A proposed shorter usage must identify what is omitted and what the interviewer can still
   establish; it must not claim full coverage of the original exercise.
3. Add organization/personal interview-method instructions through the already planned capability.
   Use them in authoring and preparation, rather than hardcoding this one worksheet as the product
   template. Keep candidate-facing prose separate from interviewer-only cues and solutions.
4. Distinguish core material, optional depth and substitutes. Existing backup material represents
   a substitute; it does not yet express a conditional branch within a question. Support compact
   interviewer-readable guidance before considering a graph editor or automated branching.
5. Consider an explicit asked/skipped marker alongside notes. Automatic timers record navigation,
   not proof that a question was asked or answered. Debrief must distinguish direct observations,
   reported experience, fallback answers and missing evidence. Lack of a particular production
   experience alone must not become an automatic proficiency score.

For later evaluation, use de-identified or synthetic cases that check concise openers, useful
strong/weak/fallback probes, preservation of the base question, candidate-grounded aiming,
cross-criterion evidence and honest budget trade-offs. Deterministic checks can verify structure
and source references; a calibrated quality judge or human review must assess conversational
usefulness. Live execution requires its own bounded provider-call authorization.
