import { ArchiveIcon, PencilIcon, RotateCcwIcon, EyeIcon, Trash2Icon } from 'lucide-react';
import { ActionsMenu } from '@umbrine/ui/components/actions-menu';
import { DropdownMenuItem } from '@umbrine/ui/components/dropdown-menu';
import { useState } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useLibraryTable } from '@umbrine/ui/hooks/use-library-table';
import { api, type Summary } from './api';
import { useFrameworkPermissions } from './useFrameworkPermissions';
import type { SkillLifecycleTarget } from './SkillLifecycleDialog';
export function useSkillsList(organizationSlug: string) {
  const { t } = useTranslation('growth');
  const permissions = useFrameworkPermissions(organizationSlug);
  const navigate = useNavigate();
  const client = useQueryClient();
  const list = useServerCollection();
  const [tagIds, setTagIds] = useState<string[]>([]);
  const [selected, setSelected] = useState<SkillLifecycleTarget | null>(null);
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
    onSuccess: (record) =>
      navigate({
        to: '/organizations/$organizationSlug/skills/$skillSlug',
        params: { organizationSlug, skillSlug: record.slug },
      }),
    meta: { errorDisplay: 'inline' },
  });
  const collection = useLibraryTable<Summary>({
    list,
    items: query.data?.items ?? [],
    total: query.data?.totalCount ?? 0,
    preferenceKey: `umbrine:growth-skills:columns:v1:${permissions.userId}:${organizationSlug}`,
    untitled: t(($) => $.untitled),
    additionalColumns: permissions.maintain
      ? [
          {
            id: 'actions',
            header: t(($) => $.tagActions),
            enableSorting: false,
            cell: ({ row }) => (
              <div className="flex flex-wrap items-center gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  render={
                    <Link
                      to="/organizations/$organizationSlug/skills/$skillSlug"
                      params={{ organizationSlug, skillSlug: row.original.slug }}
                    />
                  }
                  nativeButton={false}
                >
                  {row.original.isArchived ? (
                    <EyeIcon aria-hidden="true" />
                  ) : (
                    <PencilIcon aria-hidden="true" />
                  )}
                  {t(($) => (row.original.isArchived ? $.view : $.edit))}
                </Button>
                <ActionsMenu size="sm" recordName={row.original.name} disabled={selected !== null}>
                  <DropdownMenuItem
                    variant={row.original.isArchived ? 'default' : 'destructive'}

                    disabled={selected !== null}
                    onClick={() =>
                      setSelected({
                        ...row.original,
                        name: row.original.name || t(($) => $.untitled),
                      })
                    }
                  >
                    {row.original.isArchived ? (
                      <RotateCcwIcon aria-hidden="true" />
                    ) : row.original.publishedRevision === null ? (
                      <Trash2Icon aria-hidden="true" />
                    ) : (
                      <ArchiveIcon aria-hidden="true" />
                    )}
                    {t(($) =>
                      row.original.isArchived
                        ? $.restoreSkill
                        : row.original.publishedRevision === null
                          ? $.deleteSkill
                          : $.archiveSkill,
                    )}
                  </DropdownMenuItem>
                </ActionsMenu>
              </div>
            ),
          },
        ]
      : [],
  });
  return {
    permissions,
    list,
    query,
    tags,
    create,
    collection,
    tagIds,
    setTagIds,
    selected,
    setSelected,
    refresh: async () => {
      await client.invalidateQueries({
        queryKey: ['growth-skills', permissions.userId, organizationSlug],
      });
      await client.invalidateQueries({
        queryKey: ['growth-skill', permissions.userId, organizationSlug],
      });
      await client.invalidateQueries({
        queryKey: ['growth-skill-options', permissions.userId, organizationSlug],
      });
      await client.invalidateQueries({
        queryKey: ['roadmap-skill-options', permissions.userId, organizationSlug],
      });
    },
  };
}
