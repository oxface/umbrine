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

export function OpeningTypeProposal({
  proposal,
  organizationSlug,
}: {
  proposal: TypeProposal;
  organizationSlug: string;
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
        {proposal.criteria.map((item) => (
          <li key={item.key} className="grid gap-2 rounded-lg border border-border p-3">
            <div className="flex flex-wrap items-center gap-2">
              <Badge variant="secondary">
                {item.action === 'Reuse'
                  ? t(($) => $['types.reuse'])
                  : item.action === 'Create'
                    ? t(($) => $['types.createDraft'])
                    : t(($) => $['types.revisePublished'])}
              </Badge>
              <span className="text-sm font-medium wrap-break-word">{item.criterionName}</span>
            </div>
            <p className="m-0 text-sm text-muted-foreground">{item.reason}</p>
            {item.content && (
              <Collapsible>
                <CollapsibleTrigger
                  render={<Button variant="ghost" size="sm" className="justify-self-start" />}
                >
                  <ChevronDownIcon aria-hidden="true" />
                  {t(($) => $['types.preview'])}
                </CollapsibleTrigger>
                <CollapsibleContent className="pt-3">
                  <CriterionPreview content={item.content} />
                </CollapsibleContent>
              </Collapsible>
            )}
            {item.criterionSlug && (
              <Link
                to="/organizations/$organizationSlug/criteria/$criterionSlug/revisions/$revisionNumber"
                params={{
                  organizationSlug,
                  criterionSlug: item.criterionSlug,
                  revisionNumber: String(item.revision),
                }}
                className="text-xs underline underline-offset-4"
              >
                {t(($) => $['revision'], { number: item.revision ?? 0 })}
              </Link>
            )}
          </li>
        ))}
      </ol>
    </div>
  );
}
