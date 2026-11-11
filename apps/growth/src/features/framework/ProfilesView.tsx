import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { TextField } from '@umbrine/ui/components/text-field';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { api } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
import { FrameworkCollection } from './FrameworkCollection';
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
    onSuccess: (profile) =>
      navigate({
        to: '/organizations/$organizationSlug/target-profiles/$profileSlug',
        params: { organizationSlug, profileSlug: profile.slug },
      }),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1>{t(($) => $.profiles)}</h1>
          <p>{t(($) => $.profilesDescription)}</p>
        </div>
        {permissions.maintain && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            {t(($) => $.newProfile)}
          </Button>
        )}
      </div>
      <ErrorMessage error={permissions.query.error ?? query.error ?? create.error} />
      {!permissions.query.isPending && !permissions.view && !permissions.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {permissions.view && (
        <>
          <TextField
            label={t(($) => $.search)}
            value={list.search}
            onChange={list.setSearch}
            maxLength={200}
          />
          {query.isPending ? (
            <p role="status">{t(($) => $.loading)}</p>
          ) : (
            query.data && (
              <FrameworkCollection
                label={t(($) => $.profiles)}
                items={query.data.items}
                total={Number(query.data.totalCount)}
                list={list}
                recordLink={(record) => (
                  <Link
                    to="/organizations/$organizationSlug/target-profiles/$profileSlug"
                    params={{ organizationSlug, profileSlug: record.slug }}
                  />
                )}
              />
            )
          )}
        </>
      )}
    </div>
  );
}
