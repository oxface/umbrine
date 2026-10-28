# Frontend localization

`@umbrine/i18n` supplies one browser-side i18next instance per portal realm, React bindings,
typed English message catalogs and number/date-time formatting. It uses pinned i18next 26.5.11
and react-i18next 17.1.9. English is the only shipped language; there is no language picker or
locale persistence yet. Missing messages in an added language fall back to English.

Catalogs are grouped by owner: `common.en.ts` for shared controls/shell/permission labels,
`organization.en.ts`, `personnel.en.ts` and `errors.en.ts` for API problem-code presentation.
There is no matching backend catalog. Email templates remain the explicit backend exception.

```tsx
const { t } = useTranslation('personnel');
const label = t(($) => $['peopleView.people']);
```

Use semantic, stable keys and complete messages with named interpolation. Do not assemble a
sentence from translated words. Plural messages use i18next's `_zero`/`_one`/`_other` forms and
a `count` argument; number formatting is separate from the plural category. Catalogs are typed
`as const`, so the selector API checks message keys. Flat keys use literal dots as separators
for humans; runtime `keySeparator`/`nsSeparator` are disabled, and namespaces are explicit.
Do not use translated text as a route, enum, permission key, preference ID or stable React key.

Resolve labels during rendering rather than in module-level constants. React components/hooks
must subscribe with `useTranslation`, including adapters rendering API errors. Non-React code
may use the exported instance, but its callers must arrange reactive rendering if the locale
changes. `problemMessage` and `permissionLabel` share the same catalogs used by the UI; unknown
problem codes produce a safe generic message and unknown permission keys retain their identity.

`useLocale` exposes a subscribed primitive locale for formatter/adapter dependencies, including
under React Compiler. Pass it explicitly to rendered formatter and error/permission-label calls.
`formatNumber` and `formatDateTime` otherwise default to the current runtime locale. Date-time display defaults to the
browser zone and accepts an explicit `timeZone`; business date-only strings must not be converted
through this instant formatter. The runtime updates document language/direction when the locale
changes, without remounting routes or editors. Names and record content are never translated.
React escapes rendered interpolation; do not inject translated strings through raw HTML.

To add a language, add reviewed catalogs with matching keys, include them in runtime resources
and `supportedLngs`, then provide the chosen locale through the language/preference flow.
Review long labels, counts, dates, accessibility and direction/layout with real content before
shipping it. A test-only partial German bundle verifies runtime switching, English fallback,
interpolation, plurals and a pending draft save; it is not a shipped or reviewed product locale.

Primary API references: [React hooks](https://react.i18next.com/latest/using-with-hooks),
[typed selector keys](https://www.i18next.com/overview/typescript),
[plural forms](https://www.i18next.com/translation-function/plurals).
