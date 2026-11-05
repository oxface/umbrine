import { useTranslation } from '@umbrine/i18n';
import { CriterionSuggestionCard } from '../../../shared/criteria/CriterionSuggestionCard';
import { Badge } from '@umbrine/ui/components/badge';
import { Markdown } from '@umbrine/ui/components/markdown';
import type { components } from '@umbrine/api-client/schema';
import type { OpeningProposal as Proposal } from '../api';
export function OpeningProposal({
  proposal,
  source,
  organizationSlug,
}: {
  proposal: Proposal;
  organizationSlug: string;
  source: components['schemas']['OpeningSource'];
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid gap-4">
      <div>
        <h3 className="m-0 text-base font-semibold">{proposal.name}</h3>
        <Markdown className="mt-3">{proposal.description}</Markdown>
      </div>
      <p className="m-0 text-xs text-muted-foreground">{t(($) => $['openings.proposalHelp'])}</p>
      {proposal.scope && (
        <section
          className="grid gap-2 rounded-lg border border-border p-4"
          aria-label={t(($) => $['openings.proposedScope'])}
        >
          <h4 className="m-0 text-sm font-semibold">{t(($) => $['openings.type'])}</h4>
          <p className="m-0 text-sm">{source.typeName ?? t(($) => $['openings.noType'])}</p>
          {proposal.scope.openingType && (
            <p className="m-0 text-xs text-muted-foreground">
              {t(($) => $['revision'], { number: proposal.scope.openingType.revision })} ·{' '}
              {t(($) => $[source.typeIsPublished ? 'published' : 'draft'])}
              {' · '}
              {proposal.scope.openingType.reason}
            </p>
          )}
          <p className="m-0 text-xs text-muted-foreground">
            {t(($) => $['openings.scopeApplyHelp'])}
          </p>
        </section>
      )}
      <ol className="m-0 grid list-none gap-3 p-0">
        {proposal.requirements.map((item) => {
          const priority = item.priority;
          const criterion = source.criteria.find((x) => x.criterionSlug === item.criterionSlug);
          return (
            <li key={item.criterionSlug} className="grid gap-2 rounded-lg border border-border p-3">
              <span className="font-medium">{criterion?.content.name || item.criterionSlug}</span>
              <div className="flex flex-wrap gap-2">
                <Badge variant="secondary">
                  {item.isExcluded
                    ? t(($) => $['openings.excluded'])
                    : (criterion?.content.levels.find((level) => level.key === item.targetLevelKey)
                        ?.label ?? t(($) => $['openings.noTarget']))}
                </Badge>
                {priority && (
                  <Badge variant="outline">{t(($) => $[`openings.priority.${priority}`])}</Badge>
                )}
              </div>
              <p className="m-0 text-sm whitespace-pre-wrap">{item.assessmentNotes}</p>
            </li>
          );
        })}
      </ol>
      {proposal.scope && proposal.scope.additionalCriteria.length > 0 && (
        <section className="grid gap-3" aria-label={t(($) => $['openings.additionalCriteria'])}>
          <h4 className="m-0 text-sm font-semibold">
            {t(($) => $['openings.additionalCriteria'])}
          </h4>
          <ol className="m-0 grid list-none gap-3 p-0">
            {proposal.scope.additionalCriteria.map((item) => {
              const priority = item.priority;
              const content =
                item.criterion.content ??
                source.criteria.find((x) => x.criterionSlug === item.criterion.criterionSlug)
                  ?.content;
              return (
                <li key={item.criterion.key} className="grid gap-3">
                  <CriterionSuggestionCard
                    item={item.criterion}
                    organizationSlug={organizationSlug}
                  />
                  <div className="flex flex-wrap gap-2 px-3">
                    <Badge variant="secondary">
                      {content?.levels.find((level) => level.key === item.targetLevelKey)?.label ??
                        t(($) => $['openings.noTarget'])}
                    </Badge>
                    {priority && (
                      <Badge variant="outline">
                        {t(($) => $[`openings.priority.${priority}`])}
                      </Badge>
                    )}
                  </div>
                  {item.assessmentNotes && (
                    <p className="m-0 px-3 text-sm whitespace-pre-wrap">{item.assessmentNotes}</p>
                  )}
                </li>
              );
            })}
          </ol>
        </section>
      )}
    </div>
  );
}
