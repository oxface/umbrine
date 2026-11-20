import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { PlusIcon } from 'lucide-react';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { Input } from '@umbrine/ui/components/input';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { preparationApi, type PreparationMaterial } from './api';

export function PreparationMaterialPicker({
  organizationSlug,
  considerationSlug,
  sectionKey,
  activityKey = 0,
  personId,
  selectedSlugs,
  onSelect,
}: {
  organizationSlug: string;
  considerationSlug: string;
  sectionKey: string;
  activityKey?: number;
  personId: string;
  selectedSlugs: string[];
  onSelect: (material: PreparationMaterial) => void;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const list = useServerCollection();
  const query = useQuery({
    queryKey: [
      'preparation-materials',
      account.user.id,
      organizationSlug,
      considerationSlug,
      sectionKey,
      activityKey,
      personId,
      list.query,
    ],
    queryFn: () =>
      preparationApi.materials(
        organizationSlug,
        considerationSlug,
        sectionKey,
        personId,
        list.page.pageIndex,
        list.page.pageSize,
        list.query.search ?? '',
        activityKey,
      ),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="flex min-h-0 min-w-0 flex-1 flex-col gap-4">
      <Input
        aria-label={t(($) => $['interviewPreparation.findMaterial'])}
        placeholder={t(($) => $['interviewPreparation.findMaterial'])}
        value={list.search}
        onChange={(event) => list.setSearch(event.target.value)}
      />
      <div className="min-h-0 flex-1 overflow-y-auto overscroll-contain">
        <QueryContent state={query} loading={t(($) => $['interviewPreparation.loading'])}>
          {(result) =>
            result.items.length ? (
              <ul
                aria-label={t(($) => $['interviewPreparation.materials'])}
                className="m-0 grid list-none gap-3 p-0"
              >
                {result.items.map((item) => {
                  const selected = selectedSlugs.includes(item.slug);
                  return (
                    <li
                      key={`${item.slug}:${item.revision}`}
                      className="grid min-w-0 gap-3 rounded-lg border border-border p-4"
                    >
                      <h3 className="m-0 wrap-break-word text-sm font-medium">{item.name}</h3>
                      <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                        <Badge variant="secondary">
                          {t(($) => $[`content.kind.${item.kind}`])}
                        </Badge>
                        <span>
                          {item.estimatedMinutes == null
                            ? t(($) => $['interviewPreparation.unknown'])
                            : t(($) => $['interviewPreparation.budget'], {
                                minutes: item.estimatedMinutes,
                              })}
                        </span>
                      </div>
                      {item.technologyContext && (
                        <p className="m-0 whitespace-pre-wrap wrap-break-word text-sm text-muted-foreground">
                          {item.technologyContext}
                        </p>
                      )}
                      <Button
                        variant="outline"
                        size="sm"
                        className="justify-self-start"
                        disabled={selected}
                        onClick={() => onSelect(item)}
                      >
                        <PlusIcon aria-hidden="true" />
                        {t(
                          ($) =>
                            $[
                              selected
                                ? 'interviewPreparation.materialAdded'
                                : 'interviewPreparation.addMaterial'
                            ],
                        )}
                      </Button>
                    </li>
                  );
                })}
              </ul>
            ) : (
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $['interviewPreparation.noMaterial'])}
              </p>
            )
          }
        </QueryContent>
      </div>
      <CollectionPagination
        total={Number(query.data?.totalCount ?? 0)}
        pageIndex={list.page.pageIndex}
        pageSize={list.page.pageSize}
        onPageChange={list.setPageIndex}
        onPageSizeChange={list.setPageSize}
      />
    </div>
  );
}
