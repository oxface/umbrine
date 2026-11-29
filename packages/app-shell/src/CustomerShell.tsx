import {
  ChevronDownIcon,
  Grid2X2Icon,
  LoaderCircleIcon,
  LogInIcon,
  RefreshCwIcon,
} from 'lucide-react';
import { useRouter } from '@tanstack/react-router';
import { PortalAccountMenu } from './PortalAccountMenu';
import { useTranslation } from '@umbrine/i18n';
import { useState, type ReactNode } from 'react';
import type { ApplicationMenuItem } from './useCustomerApplications';
import { AppShell } from './AppShell';
import { usePortalContentLayout } from './content-layout';
import { ApiError } from '@umbrine/api-client';
import { AccountProvider, useSession } from '@umbrine/auth';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import {
  DropdownMenu,
  DropdownMenuTrigger,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuGroup,
} from '@umbrine/ui/components/dropdown-menu';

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
  const router = useRouter();
  const contentLayout = usePortalContentLayout();

  const session = useSession();
  const refused =
    session.error instanceof ApiError &&
    session.error.status >= 400 &&
    session.error.status < 500 &&
    session.error.status !== 408 &&
    session.error.status !== 429;
  const [rejected, setRejected] = useState(false);
  if (refused && !rejected) setRejected(true);
  else if (session.isSuccess && rejected) setRejected(false);
  // A transient retry cannot revive a session that was explicitly refused.
  const account = !refused && !rejected && session.data;

  return (
    <AppShell
      contentLayout={account ? contentLayout : 'standard'}
      initialSessionPending={session.isPending}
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
              <span className="hidden min-[375px]:inline sm:hidden">
                {t(($) => $['customerShell.apps'])}
              </span>
              <span className="hidden sm:inline">{application}</span>
              <ChevronDownIcon aria-hidden="true" className="hidden size-3 min-[375px]:block" />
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
        account && (
          <PortalAccountMenu name={account.user.displayName} csrfToken={account.csrfToken} />
        )
      }
    >
      {session.isPending ? (
        <div
          role="status"
          className="grid min-h-[40vh] place-content-center justify-items-center gap-4 text-sm text-muted-foreground"
        >
          <LoaderCircleIcon
            aria-hidden="true"
            className="size-6 animate-spin motion-reduce:animate-none"
          />
          {t(($) => $['customerShell.openingYourWorkspace'])}
        </div>
      ) : null}
      {session.error && (
        <section className="welcome">
          <h1>{application}</h1>
          {session.error instanceof ApiError && session.error.status === 401 ? (
            <a
              className={buttonVariants()}
              data-slot="button"
              href={`/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`}
            >
              <LogInIcon aria-hidden="true" />
              {t(($) => $['customerShell.signInOrCreateAnAccount'])}
              <span aria-hidden="true">↗</span>
            </a>
          ) : (
            <>
              <ErrorMessage error={session.error} />
              <Button
                disabled={session.isFetching}
                onClick={async () => {
                  const result = await session.refetch();
                  if (result.isSuccess) await router.invalidate();
                }}
              >
                <RefreshCwIcon aria-hidden="true" />
                {t(($) => $['customerShell.tryAgain'])}
              </Button>
            </>
          )}
        </section>
      )}
      {account && <AccountProvider session={account}>{children}</AccountProvider>}
    </AppShell>
  );
}
