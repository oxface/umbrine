import type { TFunction } from '@umbrine/i18n';
import type { AffiliationDefinition, AffiliationPeriod } from './api';

export function includesDay(period: AffiliationPeriod, day: string) {
  return !period.cancelledAt && period.startsOn <= day && (!period.endsOn || day <= period.endsOn);
}

export function definitionLabel(definition: AffiliationDefinition, t: TFunction<'personnel'>) {
  return definition.parentPath
    ? t(($) => $['affiliations.definitionPath'], {
        parents: definition.parentPath,
        name: definition.name,
      })
    : definition.name;
}

export function definitionType(definition: AffiliationDefinition, t: TFunction<'personnel'>) {
  if (definition.kind === 'Location') return t(($) => $['affiliations.location']);
  return t(
    ($) => $[definition.isBusinessUnit ? 'affiliations.businessUnit' : 'affiliations.department'],
  );
}
