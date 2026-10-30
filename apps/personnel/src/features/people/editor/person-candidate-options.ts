import type { components } from '@umbrine/api-client/schema';
import type { TFunction } from '@umbrine/i18n';
import type { PeoplePickerOption } from '@umbrine/ui/components/people-picker';

export function personCandidateOptions(
  candidates: components['schemas']['PersonCandidate'][],
  t: TFunction<'personnel'>,
): PeoplePickerOption[] {
  return candidates.map((candidate) => ({
    id: candidate.userId,
    label: candidate.displayName,
    reference: candidate.userId.slice(-8),
    roles: candidate.roles.map((role) => ({ id: role.id, label: role.name })),
    relationships: candidate.relationships.map((relationship) => ({
      id: relationship,
      label: t(
        ($) =>
          $[
            relationship === 'your-responsible-hr'
              ? 'candidate.yourHr'
              : relationship === 'shared-hr-responsibility'
                ? 'candidate.sharedHr'
                : 'candidate.supportedPerson'
          ],
      ),
    })),
    suggested: candidate.isSuggested,
  }));
}
