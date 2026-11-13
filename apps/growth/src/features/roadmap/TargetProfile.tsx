import { useState } from 'react';
import { useDebouncedValue } from '@umbrine/ui/hooks/use-debounced-value';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { roadmapApi, type PlanContent } from './api';
import { TargetGaps } from './TargetGaps';
import { useFrameworkPermissions } from '../framework/useFrameworkPermissions';
import { Link } from '@tanstack/react-router';
import type { Baseline } from './api';
export function TargetProfile({
  organizationSlug,
  target,
  baselines,
  onChange,
}: {
  organizationSlug: string;
  target: PlanContent['targetProfile'];
  baselines: Baseline[];
  onChange: (target: PlanContent['targetProfile']) => void;
}) {
  const { t } = useTranslation('roadmap');
  const account = useAccount();
  const permissions = useFrameworkPermissions(organizationSlug);
  const [input, setSearch] = useState('');
  const search = useDebouncedValue(input, 200);
  const list = useQuery({
    queryKey: ['roadmap-profile-options', account.user.id, organizationSlug, search],
    queryFn: () => roadmapApi.profiles(organizationSlug, search),
    meta: { errorDisplay: 'inline' },
  });
  const source = useQuery({
    queryKey: [
      'roadmap-profile-source',
      account.user.id,
      organizationSlug,
      target?.slug,
      target?.revision,
    ],
    queryFn: () => roadmapApi.profile(organizationSlug, target!.slug, target!.revision),
    enabled: !!target,
    meta: { errorDisplay: 'inline' },
  });
  const options = (list.data?.items ?? []).map((item) => ({
    value: `${item.slug}:${item.revision}`,
    label: `${item.name} · ${item.revision}`,
  }));
  const selected = target ? `${target.slug}:${target.revision}` : '';
  if (target && source.data && !search && !options.some((item) => item.value === selected))
    options.push({ value: selected, label: `${source.data.content.name} · ${target.revision}` });
  return (
    <section className="space-y-4">
      <h2>{t(($) => $.target)}</h2>
      <ErrorMessage error={list.error ?? source.error} />
      <FieldSelect
        label={t(($) => $.target)}
        onSearch={setSearch}
        loading={list.isFetching}
        value={selected}
        options={[{ value: '', label: t(($) => $.noTarget) }, ...options]}
        onChange={(value) => {
          if (!value) onChange(null);
          else {
            const [slug, revision] = value.split(':');
            onChange({ slug, revision: Number(revision) });
          }
        }}
      />
      <p className="text-sm">{t(($) => $.revisionHelp)}</p>
      {list.data && !list.data.items.length && (
        <div className="rounded-lg border border-border bg-muted/40 p-4 text-sm space-y-2">
          <p>{t(($) => $.noPublishedProfiles)}</p>
          {permissions.view && (
            <Link
              to="/organizations/$organizationSlug/target-profiles"
              params={{ organizationSlug }}
              className="font-medium text-primary underline"
            >
              {t(($) => $.target)}
            </Link>
          )}
        </div>
      )}
      {source.data && (
        <TargetGaps
          organizationSlug={organizationSlug}
          requirements={source.data.content.requirements.map((item) => ({
            ...item,
            pointKey: null,
          }))}
          baselines={baselines}
        />
      )}
    </section>
  );
}
