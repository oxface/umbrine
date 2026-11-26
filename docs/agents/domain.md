# Domain docs

1. Read the [shared domain vocabulary](../domain.md) and follow its context links to the relevant slice glossaries.
2. Find the owning slice in the [documentation index](../index.md#slices). Read its index and the specifications relevant to the work.
3. Read relevant ADRs in the owning slice's `adr/` directory. Find system-wide decisions in [Architecture](../architecture/index.md).

Use the owning glossary's terms in issues, design proposals and tests. Record shared terms in
[domain.md](../domain.md) and context terms in the owning slice's glossary.

When a proposal conflicts with an ADR, cite the decision by slice and number and explain why it
should be revisited. Record accepted decisions in the owning slice's `adr/` directory and link
them from its index.
