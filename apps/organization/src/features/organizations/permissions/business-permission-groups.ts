// Presentation taxonomy only. Permission keys and authorization remain owned by the modules.
const hiringGroups = {
  openings: 'permissionGroup.openings',
  interviewers: 'permissionGroup.interviewers',
  criteria: 'permissionGroup.criteria',
  candidates: 'permissionGroup.candidates',
  considerations: 'permissionGroup.considerations',
  'opening-types': 'permissionGroup.openingTypes',
  'interview-content': 'permissionGroup.interviewContent',
} as const;
export function permissionSubgroup(key: string) {
  const [portal, area] = key.split('.');
  if (portal === 'hiring' && area in hiringGroups)
    return hiringGroups[area as keyof typeof hiringGroups];
  if (portal === 'personnel') {
    if (key.endsWith('.assign-hr')) return 'permissionGroup.responsibility';
    if (key.endsWith('.link-accounts')) return 'permissionGroup.accountLinks';
    if (area === 'people') return 'permissionGroup.people';
    if (area === 'absence') return 'permissionGroup.absence';
  }
  return 'permissionGroup.other';
}
