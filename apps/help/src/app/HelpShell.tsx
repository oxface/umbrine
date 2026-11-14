import { Link, Outlet } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { AppShell } from '@umbrine/app-shell';
import { Button } from '@umbrine/ui/components/button';
import { ExternalLinkIcon } from 'lucide-react';

export function HelpShell() {
  const { t } = useTranslation('common');
  const organizationOrigin = import.meta.env.VITE_ORGANIZATION_ORIGIN as string | undefined;
  return (
    <AppShell
      activity={null}
      brand={
        <Link to="/" className="brand">
          <span className="brand-mark" aria-hidden="true">
            u
          </span>
          <span>
            <span className="hidden sm:inline">umbrine · </span>
            {t(($) => $['help.title'])}
          </span>
        </Link>
      }
      account={
        organizationOrigin && (
          <Button
            variant="outline"
            nativeButton={false}
            aria-label={t(($) => $['help.openUmbrine'])}
            render={<a href={organizationOrigin} />}
          >
            <ExternalLinkIcon aria-hidden="true" />
            <span className="hidden sm:inline">{t(($) => $['help.openUmbrine'])}</span>
          </Button>
        )
      }
      footer={
        <>
          Umbrine <span>{t(($) => $['help.description'])}</span>
        </>
      }
    >
      <Outlet />
    </AppShell>
  );
}
