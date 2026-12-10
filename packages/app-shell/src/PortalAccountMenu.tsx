import { useTranslation } from '@umbrine/i18n';
import { ChevronDownIcon, UserRoundIcon, LogOutIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import {
  DropdownMenu,
  DropdownMenuTrigger,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuItem,
} from '@umbrine/ui/components/dropdown-menu';

// Presentation only: each host owns its account state, session and sign-out endpoint.
// `onSignOut` runs as the sign-out form submits, before the document leaves.
export function PortalAccountMenu({
  name,
  csrfToken,
  onSignOut,
}: {
  name: string;
  csrfToken: string;
  onSignOut?: () => void;
}) {
  const { t } = useTranslation('common');
  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        render={<Button variant="ghost" className="max-w-full rounded-full px-1 sm:px-4" />}
        aria-label={t(($) => $['customerShell.accountMenu'])}
      >
        <span className="grid size-8 shrink-0 place-items-center rounded-full bg-secondary text-secondary-foreground">
          <UserRoundIcon aria-hidden="true" className="size-4" />
        </span>
        <span className="hidden max-w-44 truncate text-sm lg:inline">{name}</span>
        <ChevronDownIcon aria-hidden="true" className="hidden size-3 sm:block" />
      </DropdownMenuTrigger>
      <DropdownMenuContent className="w-64" align="end" sideOffset={8}>
        <DropdownMenuGroup>
          <DropdownMenuLabel className="wrap-break-word px-3 py-2">{name}</DropdownMenuLabel>
          <DropdownMenuSeparator />
          <form method="post" action="/auth/logout" onSubmit={onSignOut}>
            <input type="hidden" name="__RequestVerificationToken" value={csrfToken} />
            <DropdownMenuItem
              nativeButton
              closeOnClick={false}
              render={<button type="submit" />}
              className="min-h-11 w-full"
            >
              <LogOutIcon aria-hidden="true" />
              {t(($) => $['customerShell.signOut'])}
            </DropdownMenuItem>
          </form>
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
