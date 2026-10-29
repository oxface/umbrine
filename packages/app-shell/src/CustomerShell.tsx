import { useTranslation } from '@umbrine/i18n';
import type { ReactNode } from 'react';
import type { ApplicationMenuItem } from './useCustomerApplications';
import { AppShell } from './AppShell';
import { ApiError } from '@umbrine/api-client';
import { AccountProvider, useSession } from '@umbrine/auth';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  DropdownMenu,
  DropdownMenuTrigger,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuLabel,
  DropdownMenuGroup,
} from '@umbrine/ui/components/dropdown-menu';
import { Grid2X2Icon, ChevronDownIcon, LogOutIcon, UserRoundIcon } from 'lucide-react';

export function CustomerShell({
  brand,
  returnUrl,
  children,
  application,
  applications,
  organizationNavigation,
  portalNavigation,
}: {
  application: string;
  applications: ApplicationMenuItem[];
  brand: ReactNode;
  returnUrl: string;
  children: ReactNode;
  organizationNavigation?: ReactNode;
  portalNavigation?: ReactNode;
}) {
  const { t } = useTranslation('common');

  const session = useSession();
  const account = !session.error && session.data;

  return (
    <AppShell
      brand={brand}
      portalNavigation={account && portalNavigation}
      organizationNavigation={account && organizationNavigation}
      navigation={
        account && (
          <DropdownMenu>
            <DropdownMenuTrigger
              render={<Button variant="ghost" className="gap-2" />}
              aria-label={t(($) => $['customerShell.apps'])}
            >
              <Grid2X2Icon aria-hidden="true" />
              <span className="sm:hidden">{t(($) => $['customerShell.apps'])}</span>
              <span className="hidden sm:inline">{application}</span>
              <ChevronDownIcon aria-hidden="true" className="size-3" />
            </DropdownMenuTrigger>
            <DropdownMenuContent className="w-64" align="start" sideOffset={8}>
              <DropdownMenuGroup>
                <DropdownMenuLabel>{t(($) => $['customerShell.applications'])}</DropdownMenuLabel>
                {applications.map((item) => (
                  <DropdownMenuItem
                    key={item.id}
                    render={<a href={item.href} aria-current={item.current ? 'page' : undefined} />}
                    className="min-h-11 justify-between"
                  >
                    <span className="flex items-center gap-3">
                      <item.icon aria-hidden="true" />
                      {item.name}
                    </span>
                    {item.current && (
                      <span className="text-xs text-muted-foreground">
                        {t(($) => $['customerShell.current'])}
                      </span>
                    )}
                  </DropdownMenuItem>
                ))}
              </DropdownMenuGroup>
            </DropdownMenuContent>
          </DropdownMenu>
        )
      }
      account={
        account ? (
          <DropdownMenu>
            <DropdownMenuTrigger
              render={<Button variant="ghost" className="max-w-full gap-2 rounded-full" />}
              aria-label={t(($) => $['customerShell.accountMenu'])}
            >
              <span className="grid size-8 shrink-0 place-items-center rounded-full bg-secondary text-secondary-foreground">
                <UserRoundIcon aria-hidden="true" className="size-4" />
              </span>
              <span className="hidden max-w-44 truncate text-sm lg:inline">
                {account.user.displayName}
              </span>
              <ChevronDownIcon aria-hidden="true" className="size-3" />
            </DropdownMenuTrigger>
            <DropdownMenuContent className="w-64" align="end" sideOffset={8}>
              <DropdownMenuGroup>
                <DropdownMenuLabel className="wrap-break-word px-3 py-2">
                  {account.user.displayName}
                </DropdownMenuLabel>
                <DropdownMenuSeparator />
                <form method="post" action="/auth/logout">
                  <input
                    type="hidden"
                    name="__RequestVerificationToken"
                    value={account.csrfToken}
                  />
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
        ) : (
          <span className="hidden text-sm text-muted-foreground sm:inline">
            {t(($) => $['customerShell.yourCompanyConnected'])}
          </span>
        )
      }

      footer={
        <>
          Umbrine <span>{t(($) => $['customerShell.spaceToDoGoodWork'])}</span>
        </>
      }
    >
      {session.isPending ? (
        <p role="status">{t(($) => $['customerShell.openingYourWorkspace'])}</p>
      ) : session.error ? (
        <section className="welcome">
          <p className="eyebrow">{t(($) => $['customerShell.aPlaceForTheWorkBehindTheWork'])}</p>
          <h1 className="whitespace-pre-line">{t(($) => $['customerShell.headline'])}</h1>
          <p>{t(($) => $['customerShell.bringYourOrganizationItsPeopleAndTheirWork'])}</p>
          {session.error instanceof ApiError && session.error.status === 401 ? (
            <a
              className={buttonVariants()}
              data-slot="button"
              href={`/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`}
            >
              {t(($) => $['customerShell.signInOrCreateAnAccount'])}
              <span aria-hidden="true">↗</span>
            </a>
          ) : (
            <>
              <ErrorMessage error={session.error} />
              <Button onClick={() => session.refetch()}>
                {t(($) => $['customerShell.tryAgain'])}
              </Button>
            </>
          )}
        </section>
      ) : (
        <AccountProvider session={session.data!}>{children}</AccountProvider>
      )}
    </AppShell>
  );
}
