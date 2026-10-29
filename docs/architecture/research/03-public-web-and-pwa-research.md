# Public web rendering and PWA research

Research checked 29 October 2026 against official documentation and source. This is an
option assessment, not an accepted migration or implementation record. Estimates below
are engineering judgments, not vendor promises or measured Umbrine delivery times.

## Founder follow-up

The founder clarified on 29 October that SSR/SSG is curiosity, not current work. The PWA interests
are update notification/reload and offline work with unreliable connectivity, rather than merely
installation. Rendering work is deferred. The assessment below retains the alternatives as
research, not a new implementation order.

Update detection can be delivered to the current SPA independently of PWA installation: compare
a build/deployment identity and compatible API contract version, show an update prompt and use
the shared unsaved-change guard before reloading. A backend restart alone is not proof a client
reload is needed. Preserve active edits and pending inference; avoid automatic reloads or loops
during a rolling deployment. Exact version negotiation and polling/event delivery remain design.

Offline work should begin with a selected low-connectivity journey and explicit local-draft/data
rules. Distinguish temporary network interruption from authentication expiry or permission refusal;
do not silently queue business approval/publication or claim a local draft was saved on the server.
No service worker, offline business cache or update-notification implementation was added here.

## Recommendation and current fit

Keep the protected Organization, Personnel and Hiring portals as React/Vite applications.
Build a separate public landing surface with generated HTML when acquisition content is
ready. Then consider an installed portal experience for frequent users. Add request-time
rendering or offline business operations only when a concrete journey justifies them.

The [foundation](../implementation/03-foundation-implementation.md#development)
records separate frontend serving and native .NET cookie/OIDC/CSRF ownership: .NET serves
no frontend files or fallback HTML. Vite's auth/API proxy is for development; production
ingress remains separate work. Public static hosting, a JavaScript frontend renderer and
a PWA can all preserve that boundary. None requires .NET to serve HTML or a replacement
for the existing .NET business APIs.

## Nitro, SSR, static generation and RSC

Nitro is a server toolkit that can run independently of Nuxt. The current
[v3 announcement](https://nitro.build/blog/v3-beta) introduces native Vite integration;
the [release list](https://github.com/nitrojs/nitro/releases) currently identifies
`v2.13.5` as latest stable and `v3.0.260903-beta` as a prerelease. The v3 documentation
and moving examples must not be treated as guarantees of a stable v2 installation.

| Approach | Actual role | Umbrine value |
| --- | --- | --- |
| Static HTML / SSG | Produce complete HTML during the build; deploy files to static hosting | Best initial fit for public product, feature and contact pages |
| React SSR | Render HTML for each request, optionally hydrate it for interactions | Useful for public content requiring request-time freshness or personalization |
| React Server Components | Execute selected React components outside the browser, at build time or request time | Potentially reduce browser code/data waterfalls; adds component and tooling boundaries |
| Nitro | Build/run the frontend server, routes and renderer; optionally prerender output | A possible React/Vite rendering and deployment tool, independently of Nuxt |

The [Nitro Vite integration](https://nitro.build/docs/vite) composes with the React
plugin, detects an SSR entry and builds client/server output. Its
[plain React SSR example](https://nitro.build/examples/vite-ssr-react) is separate from
the [RSC example](https://github.com/nitrojs/nitro/tree/main/examples/vite-rsc), which
explicitly uses Vite's experimental RSC plugin. Installing Nitro alone does not convert
SPA pages into Server Components or generate their meaningful HTML.

[Nitro prerendering](https://nitro.build/docs/prerendering) fetches renderable routes
at build time and writes their responses to `.output/public`. Its static preset omits
the runtime server. A React renderer must first supply the content: prerendering an
empty SPA shell does not discover content produced only by browser effects. Public
routes must be enumerated or discoverable through rendered links; content changes
require another build unless a separate runtime regeneration strategy is introduced.

RSC is **not required for SEO or SSG**. React's ordinary
[static rendering API](https://react.dev/reference/react-dom/static/prerender) renders
a React tree to HTML and can omit client scripts entirely.
[React's RSC documentation](https://react.dev/reference/rsc/server-components)
separately describes build-time and request-time Server Components, and warns that
framework/bundler implementation APIs can change between React 19 minor releases.
Adopting RSC would therefore need a pinned, supported framework/toolchain and its own
benefit assessment.

Google executes JavaScript but still recommends server rendering or prerendering for
users and crawlers; some bots cannot execute JavaScript. Initial HTML should carry
the public page content, meaningful links, title, description and canonical URL.
Rendering choice alone does not establish search relevance or guarantee rankings.
([Google JavaScript SEO guidance](https://developers.google.com/search/docs/crawling-indexing/javascript/javascript-seo-basics))

**Assessment:** a small public site earns its value through content, fast complete HTML
and a clear route into the product. Nitro is reasonable to trial for React SSR/SSG,
but adds little if a handful of static pages already meet that need. Protected HR
screens have no corresponding public search-acquisition benefit.

## PWA: installed access and offline work

A useful first PWA increment is a manifest with stable app identity, name, icons,
launch URL, scope and standalone display, served over HTTPS. This gives frequent
users an app icon and dedicated window while existing business operations stay
online. Chrome's current [install-promotion criteria](https://web.dev/articles/install-criteria)
include manifest fields, HTTPS and engagement; they do not list a service worker.
Browser menu installation and automatic promotion are distinct behaviors. WebKit
also documents that [Safari 26 can install any site as a web app](https://webkit.org/blog/17333/webkit-features-in-safari-26-0/).
Installation does not imply offline data support.

For the separate portal origins, decide whether users install each portal or one
entry application. A manifest's [navigation scope](https://w3c.github.io/manifest/#scope-member)
does not automatically encompass unrelated origins. Test portal links, OIDC redirects,
logout, session expiry and return navigation in the actual installed browser/OS
combinations; a desktop Chromium result is insufficient evidence for Safari/mobile.

A second increment could cache only versioned public application assets and provide
a clear offline message. Keep `/api`, authentication, callbacks and private responses
out of service-worker caches. The [Service Workers specification](https://www.w3.org/TR/service-workers/#cache-lifetimes)
defines Cache storage independently of the HTTP cache and makes cache updates/deletion
application responsibilities; HTTP cache headers alone are not a sufficient worker
cache policy.

Offline HR reads or writes would be a separate product capability: select permitted
data, partition local storage by account/organization, decide retention/device policy,
handle logout/account changes, and explain stale access after remote permission
revocation. Writes additionally require durable queues, idempotency, reauthentication,
fresh CSRF tokens, current authorization, version conflicts and an explicit resolution
journey. Existing server-side checks still govern replay. Offline AI authoring cannot
use the current remote inference service. These are implications of Umbrine's
[identity/isolation contract](../03-identity-and-isolation.md), not benefits supplied by
a manifest or service worker.

## Indicative work and order

Assume one engineer familiar with this repo, approved copy/visual assets, existing CI
and an agreed hosting target. Bands include focused verification and review; they
exclude copywriting, custom visual design, procurement and unpredictable platform issues.

| Increment | Planning band | Completion evidence |
| --- | --- | --- |
| Small public static/SSG site, roughly 1–5 pages | 2–5 engineer-days | Complete HTML without JavaScript, metadata, responsive/accessibility checks, real production URLs/statuses and deployment |
| Nitro React SSR/SSG setup instead | 3–7 engineer-days total | Above plus pinned v3 compatibility, renderer/build/deploy checks; SSR needs runtime operations |
| RSC exploration/adoption on that public surface | 1–3 additional weeks, uncertain | Demonstrable bundle/data-flow benefit and supported upgrade/deployment path |
| Online installed experience | 2–4 days for one portal; 1–2 weeks across current portals | Manifest/icons plus installed-device auth, deep links, session and portal-switching checks |
| Public shell caching/offline message | 2–5 additional days | Update/version recovery and proof private/auth responses are never cached |
| One bounded offline read journey | 1–3 additional weeks after policy is agreed | Account/tenant isolation, expiry, logout cleanup and stale-access behavior |
| One bounded offline write journey | 4–8+ additional weeks | Durable replay, authorization, concurrency/conflict UX and failure recovery |

Original research order, superseded by the founder follow-up above: public content and static HTML first; installed access when repeat
usage warrants it; shell resilience next if useful. Revisit SSR for demonstrated
freshness needs, RSC for demonstrated rendering/bundle benefits, and offline business
data only for a selected user journey. No portal migration or new runtime is implied
by this research.
