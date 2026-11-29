# Handbook rendering

Rendering for the [Handbook page set in Employee Portal](02-behavior.md#handbook) and its [authoring/publication experience in Organization](../organization/02-behavior.md#handbook-content).

The Handbook uses Employee Portal layout and navigation with organization-supplied content,
links and document references. Organization previews and Employee Portal readers use the shared
Markdown component. It skips raw HTML, applies safe URL transformation, and supports headings,
lists, code, and tables. Any future HTML import requires an allowed subset and a maintained
sanitizer.

OWASP identifies unsanitized HTML insertion, including React's HTML escape hatch, and unvalidated URLs as XSS risks. When authored HTML formatting must be retained, it recommends HTML sanitization rather than relying on ordinary text escaping alone, and treats CSP as additional protection rather than a substitute. This guidance supports a constrained content model; it does not require an HTML import capability. [OWASP: XSS prevention](https://cheatsheetseries.owasp.org/cheatsheets/Cross_Site_Scripting_Prevention_Cheat_Sheet.html)

Publication and remaining permission/ownership decisions are recorded in the linked behavior documents.
