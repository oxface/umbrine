import type { ReactNode } from 'react';
import type { Requirement } from './api';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { roadmapApi, type PlanContent, type Baseline } from './api';
import { TargetGaps } from './TargetGaps';
import { useRoadmapOptions } from './useRoadmapOptions';
import { useFrameworkPermissions } from '../framework/useFrameworkPermissions';
import { sharedRoadmapsApi } from '../mentoring/api';

export function TargetProfile({
  organizationSlug,
  target,
  baselines,
  onChange,
  sharedPersonSlug,
  planning,
}: {
  organizationSlug: string;
  target: PlanContent['targetProfile'];
  baselines: Baseline[];
  onChange?: (target: PlanContent['targetProfile']) => void;
  sharedPersonSlug?: string;
  planning?: (requirements: Requirement[]) => ReactNode;
}) {
  const { t } = useTranslation('roadmap');
  const { user } = useAccount();
  const source = useQuery({
    queryKey: [
      ...(sharedPersonSlug
        ? ['growth-shared', user.id, organizationSlug, sharedPersonSlug, 'profile']
        : ['roadmap-profile-source', user.id, organizationSlug]),
      target?.slug,
      target?.revision,
    ],
    queryFn: () =>
      sharedPersonSlug
        ? sharedRoadmapsApi.profile(
            organizationSlug,
            sharedPersonSlug,
            target!.slug,
            target!.revision,
          )
        : roadmapApi.profile(organizationSlug, target!.slug, target!.revision),
    enabled: !!target,
    meta: { errorDisplay: 'inline' },
  });
  return (
    <section className="space-y-4">
      <h2>{t(($) => $.target)}</h2>
      {onChange && (
        <TargetProfilePicker
          organizationSlug={organizationSlug}
          target={target}
          name={source.data?.content.name}
          onChange={onChange}
        />
      )}
      <p className="text-sm">{t(($) => $.revisionHelp)}</p>
      {target ? (
        <QueryContent state={source} loading={t(($) => $.loading)}>
          {(profile) => (
            <>
              <h3>{profile.content.name}</h3>
              {profile.content.description && (
                <p className="whitespace-pre-wrap wrap-break-word">{profile.content.description}</p>
              )}
              <TargetGaps
                organizationSlug={organizationSlug}
                sharedPersonSlug={sharedPersonSlug}
                requirements={profile.content.requirements.map((item) => ({
                  ...item,
                  pointKey: null,
                }))}
                baselines={baselines}
                planning={planning}
              />
            </>
          )}
        </QueryContent>
      ) : (
        !onChange && <p>{t(($) => $.noTarget)}</p>
      )}
    </section>
  );
}

function TargetProfilePicker({
  organizationSlug,
  target,
  name,
  onChange,
}: {
  organizationSlug: string;
  target: PlanContent['targetProfile'];
  name?: string;
  onChange: (target: PlanContent['targetProfile']) => void;
}) {
  const { t } = useTranslation('roadmap');
  const permissions = useFrameworkPermissions(organizationSlug);
  const picker = useRoadmapOptions(organizationSlug, 'profiles');
  const list = picker.query;
  const options = picker.items.map((item) => ({
    value: `${item.slug}:${item.revision}`,
    label: `${item.name} · ${item.revision}`,
  }));
  const selected = target ? `${target.slug}:${target.revision}` : '';
  if (target && name && !picker.input && !options.some((item) => item.value === selected))
    options.push({ value: selected, label: `${name} · ${target.revision}` });
  return (
    <>
      <ErrorMessage error={list.error} />
      <FieldSelect
        label={t(($) => $.target)}
        {...picker.field}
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
      {list.data && !picker.search && !picker.input && !list.isFetching && !picker.items.length && (
        <div className="space-y-2 rounded-lg border border-border bg-muted/40 p-4 text-sm">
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
    </>
  );
}
