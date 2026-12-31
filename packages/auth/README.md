# Shared customer portal packages

`@umbrine/auth` owns customer session transport/loading (`useSession`) and the authenticated
account context (`AccountProvider`, `useAccount`). It uses the native backend cookie and CSRF
session result; it stores no bearer tokens. Each portal supplies its own TanStack Query client,
so private account caches and lifecycle remain local to that portal. `configureCustomerSession`
and `configureStaffSession` bind that client to the session lifecycle: ending, refusing or
replacing the session purges other cached results, same-origin documents of the portal share
sign-out and identity signals, and a resumed document holds its content until the session is
confirmed. The shells read that state through `useSessionLifecycle`; see
[authentication and request proof](../../docs/architecture/03-ui-and-calendar.md#authentication-and-request-proof).

`@umbrine/app-shell` exports a presentation-only `AppShell` with brand, account, footer and
content slots. Its separate `@umbrine/app-shell/customer` export composes auth with the common
welcome screen, retry/sign-in, account menu and Apps menu presentation. Applications pass their router's brand
link, application name/catalogue links, local return URL and routed content; the package has no router dependency.

`@umbrine/ui` owns shared controls, `ErrorMessage` and common CSS theme variables.
`@umbrine/api-client` owns generated contracts and transport. Business API wrappers, permissions,
queries, drafts and views stay with their owning applications. Share additional hooks when
behavior is actually common; do not move Personnel editing or Organization administration
into auth or shell packages.

Shell and base styles consume theme variables and the brand is a slot, so later organization
branding can be applied consistently. Branding configuration/loading and organization-specific
logos are not implemented; choose their ownership when that feature is introduced.

The [foundation guide](../../docs/architecture/implementation/03-foundation-implementation.md) owns setup and
verification; the [identity strategy](../../docs/architecture/03-identity-and-isolation.md)
explains cookies, provider SSO, admission and module permissions.
