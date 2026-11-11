import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { api } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
import { FrameworkCollection } from './FrameworkCollection';
import { TagChoices } from './TagChoices';
export function SkillsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const navigate = useNavigate();
  const list = useServerCollection();
  const [tagIds, setTagIds] = useState<string[]>([]);
  const query = useQuery({
    queryKey: ['growth-skills', permissions.userId, organizationSlug, list.query, tagIds],
    queryFn: () => api.skills(organizationSlug, { ...list.query, tagIds }),
    enabled: permissions.view,
    meta: { errorDisplay: 'inline' },
  });
  const tags = useQuery({
    queryKey: ['growth-tags', permissions.userId, organizationSlug],
    queryFn: () => api.tags(organizationSlug),
    enabled: permissions.view,
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    mutationFn: () => api.createSkill(organizationSlug),
    onSuccess: (skill) =>
      navigate({
        to: '/organizations/$organizationSlug/skills/$skillSlug',
        params: { organizationSlug, skillSlug: skill.slug },
      }),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1>{t(($) => $.skills)}</h1>
          <p>{t(($) => $.skillsDescription)}</p>
        </div>
        {permissions.maintain && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            {t(($) => $.newSkill)}
          </Button>
        )}
      </div>
      <ErrorMessage error={permissions.query.error ?? query.error ?? tags.error ?? create.error} />
      {!permissions.query.isPending && !permissions.view && !permissions.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {permissions.view && (
        <>
          <div className="grid gap-4 sm:grid-cols-[1fr_15rem]">
            <TextField
              label={t(($) => $.search)}
              value={list.search}
              onChange={list.setSearch}
              maxLength={200}
            />
            <FieldSelect
              label={t(($) => $.state)}
              value={list.state}
              onChange={list.setState}
              options={[
                { value: '', label: t(($) => $.anyState) },
                { value: 'draft', label: t(($) => $.draft) },
                { value: 'published', label: t(($) => $.published) },
              ]}
            />
          </div>
          <details>
            <summary className="cursor-pointer text-sm font-medium">
              {t(($) => $.tagFilter)}
            </summary>
            <p className="text-sm">{t(($) => $.tagFilterHelp)}</p>
            <TagChoices
              tags={tags.data ?? []}
              selected={tagIds}
              onChange={(ids) => {
                setTagIds(ids);
                list.setPageIndex(0);
              }}
            />
          </details>
          {query.isPending ? (
            <p role="status">{t(($) => $.loading)}</p>
          ) : (
            query.data && (
              <FrameworkCollection
                label={t(($) => $.skills)}
                items={query.data.items}
                total={Number(query.data.totalCount)}
                list={list}
                recordLink={(record) => (
                  <Link
                    to="/organizations/$organizationSlug/skills/$skillSlug"
                    params={{ organizationSlug, skillSlug: record.slug }}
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
