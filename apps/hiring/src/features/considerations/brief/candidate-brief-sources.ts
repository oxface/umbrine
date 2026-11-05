export const candidateBriefSources = [
  { key: 'cv', field: 'cvText', label: 'cases.cv' },
  { key: 'screening-notes', field: 'screeningNotes', label: 'cases.screening' },
  { key: 'candidate-background', field: 'backgroundNotes', label: 'candidate.backgroundNotes' },
] as const;

export function candidateBriefSourceLabel(key: string) {
  return candidateBriefSources.find((source) => source.key === key)?.label ?? 'brief.unknownSource';
}
