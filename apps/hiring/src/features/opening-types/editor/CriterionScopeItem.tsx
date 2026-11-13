import { useTranslation } from '@umbrine/i18n';
import { ArrowUpIcon, ArrowDownIcon, Trash2Icon, ChevronDownIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { useCriterionReference } from '@/shared/criteria/useCriterionReference';
import { CriterionReferenceSummary } from '@/shared/criteria/CriterionReferenceSummary';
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
  const {
    query,
    detailQuery: detail,
    options,
    name,
  } = useCriterionReference(organizationSlug, reference);
  return (
    <section
      className="grid min-w-0 gap-4 rounded-lg border border-border bg-card p-4"
      aria-label={name}
    >
      <QueryContent state={query} loading={t(($) => $['loadingCriterion'])}>
        {(revision) => (
          <>
            <div className="flex flex-wrap items-start justify-between gap-3">
              <CriterionReferenceSummary
                organizationSlug={organizationSlug}
                reference={reference}
                revision={revision}
                criterion={detail.data}
                name={name}
              />
              {canChangeReference && (
                <div className="flex gap-1">
                  <Button
                    size="icon"
                    variant="ghost"
                    aria-label={t(($) => $['types.up'], { name })}
                    title={t(($) => $['types.up'], { name })}
                    disabled={first}
                    onClick={() => onMove(-1)}
                  >
                    <ArrowUpIcon aria-hidden="true" />
                  </Button>
                  <Button
                    size="icon"
                    variant="ghost"
                    aria-label={t(($) => $['types.down'], { name })}
                    title={t(($) => $['types.down'], { name })}
                    disabled={last}
                    onClick={() => onMove(1)}
                  >
                    <ArrowDownIcon aria-hidden="true" />
                  </Button>
                  <Button
                    size="icon"
                    variant="ghost"
                    aria-label={t(($) => $['types.remove'], { name })}
                    title={t(($) => $['types.remove'], { name })}
                    onClick={onRemove}
                  >
                    <Trash2Icon aria-hidden="true" />
                  </Button>
                </div>
              )}
            </div>
            {canChangeReference && (
              <FieldSelect
                label={t(($) => $['types.changeRevision'], { name })}
                value={String(reference.revision)}
                options={options}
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
    </section>
  );
}
