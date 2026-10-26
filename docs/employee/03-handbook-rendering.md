# Handbook rendering

Technical direction for the [Handbook page set in Employee Portal](02-behavior.md#handbook) and its [authoring/publication experience in Organization](../organization/02-behavior.md#handbook-content); no renderer, editor or sanitizer package has been selected.

The Handbook page set uses Umbrine-owned Employee Portal layout/navigation and supported entry types with organization-supplied content, links and document references. Start with a controlled Markdown-based authoring/rendering path. Do not infer arbitrary HTML support from the ability to supply content. If HTML is later accepted, define an allowed subset and use a maintained sanitizer; do not implement sanitization with ad hoc string replacement. Disabling raw HTML and constraining link/resource schemes also matters for Markdown rendering. No sanitizer package or rich-text editor is selected by this discussion.

**Web findings, reviewed 15 October 2026:** OWASP identifies unsanitized HTML insertion, including React's HTML escape hatch, and unvalidated URLs as XSS risks. When authored HTML formatting must be retained, it recommends HTML sanitization rather than relying on ordinary text escaping alone, and treats CSP as additional protection rather than a substitute. These findings support a constrained content model; they do not require an HTML import capability. [OWASP: XSS prevention](https://cheatsheetseries.owasp.org/cheatsheets/Cross_Site_Scripting_Prevention_Cheat_Sheet.html)

The external finding was recorded on 15 October 2026 and was not freshly verified during documentation cleanup. Publication and remaining permission/ownership decisions are recorded in the linked behavior documents.
