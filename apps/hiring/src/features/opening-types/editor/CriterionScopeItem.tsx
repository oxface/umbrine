import { useQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { ArrowUpIcon, ArrowDownIcon, Trash2Icon, ChevronDownIcon } from 'lucide-react';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { useCriterionRevisions } from '@/shared/criteria/useCriterionRevisions';
import { CriterionRevisionNotice } from '@/shared/criteria/CriterionRevisionNotice';
import { api } from '../../criteria/api';
import { CriterionPreview } from '../../criteria/CriterionPreview';
import type { CriterionReference } from '../api';

// Reference commands change the Opening type scope; rubric content is always read-only here.
export function CriterionScopeItem({
  organizationSlug,
  reference,
  canChangeReference,
  first,
  last,
  onChange,
  onRemove,
  onMove,
}: {
  organizationSlug: string;
  reference: CriterionReference;
  canChangeReference: boolean;
  first: boolean;
  last: boolean;
  onChange: (revision: number) => void;
  onRemove: () => void;
  onMove: (direction: number) => void;
}) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const query = useQuery({
    queryKey: [
      'criterion-revision',
      account.user.id,
      organizationSlug,
      reference.criterionSlug,
      String(reference.revision),
    ],
    queryFn: () =>
      api.getRevision(organizationSlug, reference.criterionSlug, Number(reference.revision)),
    refetchInterval: (query) => (query.state.data?.isPublished === false ? 10000 : false),
    meta: { errorDisplay: 'inline' },
  });
  const { query: detail, options } = useCriterionRevisions(
    organizationSlug,
    reference.criterionSlug,
  );
  const name = query.data?.content.name || t(($) => $['untitled']);
  return (
    <li
      className="grid min-w-0 gap-4 rounded-lg border border-border bg-card p-4"
      aria-label={name}
    >
      <QueryContent state={query} loading={t(($) => $['loadingCriterion'])}>
        {(revision) => (
          <>
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div className="grid min-w-0 gap-2">
                <Link
                  className="wrap-break-word font-medium underline underline-offset-4"
                  to={
                    revision.isPublished
                      ? '/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber'
                      : '/organizations/$organizationSlug/criteria/$criterionSlug'
                  }
                  params={
                    revision.isPublished
                      ? {
                          organizationSlug,
                          criterionSlug: reference.criterionSlug,
                          revisionNumber: String(reference.revision),
                        }
                      : { organizationSlug, criterionSlug: reference.criterionSlug }
                  }
                >
                  {name}
                </Link>
                <div className="flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
                  <span>{t(($) => $['revision'], { number: reference.revision })}</span>
                  <Badge variant="secondary">
                    {revision.isPublished ? t(($) => $['types.published']) : t(($) => $['draft'])}
                  </Badge>
                </div>
              </div>
              {canChangeReference && (
                <div className="flex gap-1">
                  <Button
                    size="icon"
                    variant="ghost"
                    aria-label={t(($) => $['types.up'], { name })}
                    disabled={first}
                    onClick={() => onMove(-1)}
                  >
                    <ArrowUpIcon aria-hidden="true" />
                  </Button>
                  <Button
                    size="icon"
                    variant="ghost"
                    aria-label={t(($) => $['types.down'], { name })}
                    disabled={last}
                    onClick={() => onMove(1)}
                  >
                    <ArrowDownIcon aria-hidden="true" />
                  </Button>
                  <Button
                    size="icon"
                    variant="ghost"
                    aria-label={t(($) => $['types.remove'], { name })}
                    onClick={onRemove}
                  >
                    <Trash2Icon aria-hidden="true" />
                  </Button>
                </div>
              )}
            </div>
            <CriterionRevisionNotice
              organizationSlug={organizationSlug}
              selectedRevision={reference.revision}
              criterion={detail.data}
            />
            {canChangeReference && (
              <FieldSelect
                label={t(($) => $['types.changeRevision'], { name })}
                value={String(reference.revision)}
                options={
                  options.length
                    ? options
                    : [
                        {
                          value: String(reference.revision),
                          label: t(($) => $['revision'], { number: reference.revision }),
                        },
                      ]
                }
                disabled={detail.isPending || detail.isError}
                onChange={(value) => onChange(Number(value))}
              />
            )}
            <Collapsible>
              <Button variant="ghost" size="sm" render={<CollapsibleTrigger />}>
                <ChevronDownIcon aria-hidden="true" />
                {t(($) => $['types.preview'])}
              </Button>
              <CollapsibleContent className="pt-4">
                <CriterionPreview content={revision.content} />
              </CollapsibleContent>
            </Collapsible>
          </>
        )}
      </QueryContent>
      <ErrorMessage error={detail.error} />
    </li>
  );
}
