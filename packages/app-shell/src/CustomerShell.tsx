import type { ReactNode } from 'react';
import { AppShell } from './AppShell';
import { ApiError } from '@umbrine/api-client';
import { AccountProvider, useSession } from '@umbrine/auth';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';

export function CustomerShell({
  brand,
  returnUrl,
  children,
}: {
  brand: ReactNode;
  returnUrl: string;
  children: ReactNode;
}) {
  const session = useSession();
  const account = !session.error && session.data;

  return (
    <AppShell
      brand={brand}
      account={
        <>
          {account ? account.user.displayName : 'Your company, connected'}
          {account && (
            <form method="post" action="/auth/logout">
              <input type="hidden" name="__RequestVerificationToken" value={account.csrfToken} />
              <Button variant="link" className="text-button" type="submit">
                Sign out
              </Button>
            </form>
          )}
        </>
      }
      footer={
        <>
          Umbrine <span>Space to do good work.</span>
        </>
      }
    >
      {session.isPending ? (
        <p role="status">Opening your workspace…</p>
      ) : session.error ? (
        <section className="welcome">
          <p className="eyebrow">A place for the work behind the work</p>
          <h1>
            Make room for
            <br />
            your next chapter.
          </h1>
          <p>Bring your organization, its people, and their work together.</p>
          {session.error instanceof ApiError && session.error.status === 401 ? (
            <a
              className={buttonVariants()}
              data-slot="button"
              href={`/auth/login?returnUrl=${encodeURIComponent(returnUrl)}`}
            >
              Sign in or create an account <span aria-hidden="true">↗</span>
            </a>
          ) : (
            <>
              <ErrorMessage error={session.error} />
              <Button onClick={() => session.refetch()}>Try again</Button>
            </>
          )}
        </section>
      ) : (
        <AccountProvider session={session.data!}>{children}</AccountProvider>
      )}
    </AppShell>
  );
}
