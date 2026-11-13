import { HistoryIcon, RouteIcon } from 'lucide-react';
import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { buttonVariants } from '@umbrine/ui/components/button';

export function RoadmapNavigation({
  organizationSlug,
  sharedPersonSlug,
  history,
}: {
  organizationSlug: string;
  sharedPersonSlug?: string;
  history: boolean;
}) {
  const { t } = useTranslation('roadmap');
  return (
    <nav className="flex flex-wrap gap-2" aria-label={t(($) => $.roadmaps)}>
      {sharedPersonSlug ? (
        <>
          <Link
            className={buttonVariants({ variant: 'outline' })}
            to="/organizations/$organizationSlug/shared-roadmaps/$personSlug"
            params={{ organizationSlug, personSlug: sharedPersonSlug }}
            search={{}}
          >
            <RouteIcon aria-hidden="true" />
            {t(($) => $.currentRoadmap)}
          </Link>
          <Link
            className={buttonVariants({ variant: history ? 'secondary' : 'outline' })}
            to="/organizations/$organizationSlug/shared-roadmaps/$personSlug"
            params={{ organizationSlug, personSlug: sharedPersonSlug }}
            search={{ view: 'history' }}
          >
            <HistoryIcon aria-hidden="true" />
            {t(($) => $.roadmapHistory)}
          </Link>
        </>
      ) : (
        <>
          <Link
            className={buttonVariants({ variant: 'outline' })}
            to="/organizations/$organizationSlug/roadmap"
            params={{ organizationSlug }}
            search={{}}
          >
            <RouteIcon aria-hidden="true" />
            {t(($) => $.currentRoadmap)}
          </Link>
          <Link
            className={buttonVariants({ variant: history ? 'secondary' : 'outline' })}
            to="/organizations/$organizationSlug/roadmap"
            params={{ organizationSlug }}
            search={{ view: 'history' }}
          >
            <HistoryIcon aria-hidden="true" />
            {t(($) => $.roadmapHistory)}
          </Link>
        </>
      )}
    </nav>
  );
}
