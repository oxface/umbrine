import { useTranslation } from '@umbrine/i18n';
import { CriterionSuggestionCard } from '../../../shared/criteria/CriterionSuggestionCard';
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
        {proposal.criteria.map((item) => (
          <li key={item.key}>
            <CriterionSuggestionCard
              item={item}
              organizationSlug={organizationSlug}
              change={changes.find((candidate) => candidate.key === item.key)}
            />
          </li>
        ))}
      </ol>
    </div>
  );
}
