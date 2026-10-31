import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { ChevronDownIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import {
  Collapsible,
  CollapsibleTrigger,
  CollapsibleContent,
} from '@umbrine/ui/components/collapsible';
import { CriterionPreview } from '../../criteria/CriterionPreview';
import { Badge } from '@umbrine/ui/components/badge';
import type { TypeProposal } from '../api';
import type { components } from '@umbrine/api-client/schema';

export function OpeningTypeProposal({
  proposal,
  organizationSlug,
  changes = [],
}: {
  proposal: TypeProposal;
  organizationSlug: string;
  changes?: components['schemas']['OpeningTypeConversation']['changes'];
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid min-w-0 gap-4">
      <div className="space-y-2">
        <h3 className="m-0 text-base font-semibold">{proposal.name}</h3>
        <p className="m-0 text-sm whitespace-pre-wrap">{proposal.description}</p>
      </div>
      <p className="m-0 text-xs text-muted-foreground">{t(($) => $['types.assistantReview'])}</p>
      <ol className="m-0 grid list-none gap-3 p-0">
        {proposal.criteria.map((item) => {
          const change = changes.find((candidate) => candidate.key === item.key);
          return (
            <li key={item.key} className="grid gap-2 rounded-lg border border-border p-3">
              <div className="flex flex-wrap items-center gap-2">
                <Badge variant="secondary">
                  {item.action === 'Reuse' && item.changeIntent
                    ? t(($) => $['types.editInCriterion'])
                    : item.changeIntent === 'Extend'
                      ? t(($) => $['types.extend'])
                      : item.action === 'Reuse'
                        ? t(($) => $['types.reuse'])
                        : item.action === 'Create'
                          ? t(($) => $['types.createDraft'])
                          : t(($) => $['types.revisePublished'])}
                </Badge>
                <span className="text-sm font-medium wrap-break-word">{item.criterionName}</span>
              </div>
              <p className="m-0 text-sm text-muted-foreground">{item.reason}</p>
              {item.action === 'Reuse' && item.changeIntent && (
                <p className="m-0 text-xs text-muted-foreground">
                  {t(($) => $['types.reconcilePending'])}
                </p>
              )}
              {change && Number(change.otherOpeningTypeCount) > 0 && (
                <p role="note" className="m-0 text-xs text-muted-foreground">
                  {t(($) => $['types.sharedDraft'], {
                    count: Number(change.otherOpeningTypeCount),
                  })}
                </p>
              )}
              {item.content && (
                <Collapsible>
                  <CollapsibleTrigger
                    render={<Button variant="ghost" size="sm" className="justify-self-start" />}
                  >
                    <ChevronDownIcon aria-hidden="true" />
                    {t(($) => $['types.preview'])}
                  </CollapsibleTrigger>
                  <CollapsibleContent className="pt-3">
                    <div className="grid gap-5">
                      {change && (
                        <section className="grid gap-3" aria-label={t(($) => $['types.before'])}>
                          <h4 className="m-0 text-sm font-semibold">
                            {t(($) => $['types.before'])}
                          </h4>
                          <CriterionPreview content={change.before} />
                        </section>
                      )}
                      <section className="grid gap-3" aria-label={t(($) => $['types.after'])}>
                        {item.action === 'Revise' && (
                          <h4 className="m-0 text-sm font-semibold">
                            {t(($) => $['types.after'])}
                          </h4>
                        )}
                        <CriterionPreview content={item.content} />
                      </section>
                    </div>
                  </CollapsibleContent>
                </Collapsible>
              )}
              {item.criterionSlug && (
                <Link
                  to={
                    item.action === 'Reuse' && item.changeIntent
                      ? '/organizations/$organizationSlug/criteria/$criterionSlug'
                      : '/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber'
                  }
                  params={
                    item.action === 'Reuse' && item.changeIntent
                      ? { organizationSlug, criterionSlug: item.criterionSlug }
                      : {
                          organizationSlug,
                          criterionSlug: item.criterionSlug,
                          revisionNumber: String(item.revision),
                        }
                  }
                  className="text-xs underline underline-offset-4"
                >
                  {item.action === 'Reuse' && item.changeIntent
                    ? t(($) => $['types.editCriterion'])
                    : t(($) => $['revision'], { number: item.revision ?? 0 })}
                </Link>
              )}
            </li>
          );
        })}
      </ol>
    </div>
  );
}
