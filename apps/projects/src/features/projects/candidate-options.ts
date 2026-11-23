import type { ProjectAssignmentCandidate } from './api';

export function candidateOptions(
  people: readonly ProjectAssignmentCandidate[],
  disambiguate: (person: ProjectAssignmentCandidate) => string,
) {
  const nameCounts = new Map<string, number>();
  for (const person of people) {
    nameCounts.set(person.displayName, (nameCounts.get(person.displayName) ?? 0) + 1);
  }

  return people.map((person) => ({
    value: person.id,
    label:
      (nameCounts.get(person.displayName) ?? 0) > 1 ? disambiguate(person) : person.displayName,
  }));
}
