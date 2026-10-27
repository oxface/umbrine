# Umbrine UI

`@umbrine/ui` is the private pnpm package for shared controls, component variants and
Tailwind theme tokens. Application routes, business rules and account state stay in
applications; layout composition lives in `@umbrine/app-shell`.

Button, Input, Badge and Checkbox come from the official shadcn **Base UI** registry
(`base-nova`), installed with the pinned shadcn 4.22.1 CLI. These are owned source files,
not a dependency on a prebuilt shadcn component library. Their upstream MIT license is
retained in [LICENSE.md](LICENSE.md). Umbrine customizes the palette and default button/input
height to 44px.

```tsx
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { Badge } from '@umbrine/ui/components/badge';
import { Checkbox } from '@umbrine/ui/components/checkbox';
```

Import `@umbrine/ui/styles.css` once from each application's main stylesheet. It owns the
Tailwind import, semantic theme tokens and an explicit source scan for shared components.
Prefer the shadcn **Base UI** registry for new shared controls, using Tailwind utilities and
semantic theme tokens for styling, variants and states. Reuse these controls in both portals.
Keep custom CSS focused on theme definitions and necessary base styles. Simple semantic
helpers such as `ErrorMessage` use Tailwind directly. Icons use the pinned `lucide-react`
package matching the configured icon library.

Keep page-specific spacing/layout in the application. Use `buttonVariants()` for navigation
anchors so they retain link semantics, and `Button` for actions.

From the repository root:

```bash
pnpm ui:add dialog
pnpm check:web
```

The application's `components.json` directs shared controls into this package and keeps
application blocks local. It and the package configuration use the same Base UI style.
Review generated source/dependency/theme changes and format them with repository tooling;
regeneration can replace local customizations. Add components as they become useful.

The consuming Vite app runs React Compiler over application and linked workspace source.
The package exposes source exports for that build; it has no separate bundling step.
