import { Link, Outlet, useLocation } from '@tanstack/react-router';
import { AppShell } from '@umbrine/app-shell';
import { ApiError } from '../api';
import { Account } from '../account/AccountContext';
import { useSession } from '../account/useSession';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { ErrorMessage } from '../components/ErrorMessage';

export function ApplicationShell() {
  const session = useSession();
  const location = useLocation();
  const account = !session.error && session.data;

  return (
    <AppShell
      brand={
        <Link to="/" className="brand">
          <span className="brand-mark">u</span>umbrine
        </Link>
      }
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
              href={`/auth/login?returnUrl=${encodeURIComponent(location.href)}`}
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
        <Account.Provider key={session.data!.user.id} value={session.data!}>
          <Outlet />
        </Account.Provider>
      )}
    </AppShell>
  );
}
