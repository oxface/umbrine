import { ContextHelp } from '@umbrine/app-shell/help';
import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { LibraryCollection } from '@umbrine/ui/components/library-collection';
import { useLibraryTable } from '@umbrine/ui/hooks/use-library-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { api } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
export function ProfilesView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const navigate = useNavigate();
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['growth-profiles', permissions.userId, organizationSlug, list.query],
    queryFn: () => api.profiles(organizationSlug, list.query),
    enabled: permissions.view,
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    mutationFn: () => api.createProfile(organizationSlug),
    onSuccess: (record) =>
      navigate({
        to: '/organizations/$organizationSlug/target-profiles/$profileSlug',
        params: { organizationSlug, profileSlug: record.slug },
      }),
    meta: { errorDisplay: 'inline' },
  });
  const collection = useLibraryTable({
    list,
    items: query.data?.items ?? [],
    total: query.data?.totalCount ?? 0,
    preferenceKey: `umbrine:growth-profiles:columns:v1:${permissions.userId}:${organizationSlug}`,
    untitled: t(($) => $.untitled),
  });
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1 className="mb-2">{t(($) => $.profiles)}</h1>
            <ContextHelp
              label={t(($) => $.profiles)}
              article="growth/framework"
              section="profiles"
            />
          </div>
          <p className="m-0 text-sm">{t(($) => $.profilesDescription)}</p>
        </div>
        {permissions.maintain && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $.newProfile)}
          </Button>
        )}
      </div>
      <ErrorMessage error={permissions.query.error ?? query.error ?? create.error} />
      {!permissions.query.isPending && !permissions.view && !permissions.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {permissions.view && (
        <LibraryCollection
          collection={collection}
          query={query}
          labels={{
            title: t(($) => $.profiles),
            description: t(($) => $.profilesDescription),
            search: t(($) => $.search),
            loading: t(($) => $.loading),
            empty: t(($) => $.empty),
          }}
          recordLink={(record) => (
            <Link
              to="/organizations/$organizationSlug/target-profiles/$profileSlug"
              params={{ organizationSlug, profileSlug: record.slug }}
            />
          )}
        />
      )}
    </div>
  );
}
