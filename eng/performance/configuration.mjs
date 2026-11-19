// Shared by the Node harness and k6. Keep selectors/load shapes independent of workflow logic.
export const workflows = {
  'hiring-criteria': {
    label: 'Hiring / Criteria authoring',
    execute: 'criteriaAuthoring',
    complete: 'publishCriteria',
  },
  'personnel-profiles': {
    label: 'Personnel / Profile editing',
    execute: 'personnelProfiles',
    complete: 'applyProfiles',
  },
  'growth-reviews': {
    label: 'Growth / Performance reviews',
    execute: 'growthReviews',
    complete: 'completeGrowthReviews',
  },
};
export const datasets = {
  small: {
    criteria: 200,
    people: 100,
    historicalRecords: 5,
    revisions: 3,
    draftChanges: 5,
    reviewSkills: 8,
  },
  large: {
    criteria: 500,
    people: 1000,
    historicalRecords: 20,
    revisions: 6,
    draftChanges: 12,
    reviewSkills: 20,
  },
};
export const profiles = {
  smoke: [{ name: 'smoke', vus: 3, seconds: 15 }],
  baseline: [
    { name: 'baseline', vus: 1, seconds: 20 },
    { name: 'steady', vus: 4, seconds: 30 },
    { name: 'concurrent', vus: 8, seconds: 30 },
    { name: 'recovery', vus: 4, seconds: 60 },
  ],
  steady: [
    { name: 'baseline', vus: 1, seconds: 20 },
    { name: 'steady', vus: 6, seconds: 300 },
    { name: 'recovery', vus: 3, seconds: 30 },
  ],
};

export function configuration(selection = {}) {
  const selected = selection.workflows || 'all';
  const chosen =
    selected === 'all' ? Object.keys(workflows) : selected.split(',').map((value) => value.trim());
  if (
    !chosen.length ||
    new Set(chosen).size !== chosen.length ||
    chosen.some((id) => !Object.hasOwn(workflows, id))
  )
    throw new Error(
      `Unknown/duplicate performance workflows. Choose all or ${Object.keys(workflows).join(', ')}.`,
    );
  const profile = selection.profile || 'smoke';
  const dataset = selection.dataset || 'small';
  if (!Object.hasOwn(profiles, profile))
    throw new Error(
      'Performance profile must be smoke, baseline or steady; stress is not configured.',
    );
  if (!Object.hasOwn(datasets, dataset))
    throw new Error('Performance dataset must be small or large.');
  const steps = profiles[profile];
  return {
    workflows: chosen,
    profile,
    dataset,
    size: datasets[dataset],
    steps,
    // Cover k6's globally unique VU IDs even when separate scenarios allocate separate pools.
    slots: (steps.reduce((sum, step) => sum + step.vus, 0) + 1) * chosen.length,
    maxVusPerWorkflow: Math.max(...steps.map((step) => step.vus)),
    authors: 3,
    completions: 9,
  };
}

export function scenarios(config, warmup = false) {
  const result = {};
  for (const id of config.workflows) {
    const workflow = workflows[id];
    let start = 0;
    for (const step of warmup
      ? [{ name: 'warmup', vus: config.authors, seconds: 10 }]
      : config.steps) {
      result[`${id}_${step.name}`] = {
        executor: 'constant-vus',
        exec: workflow.execute,
        vus: step.vus,
        duration: `${step.seconds}s`,
        startTime: `${start}s`,
        gracefulStop: '5s',
        tags: { workflow: id, phase: step.name },
      };
      start += step.seconds + 5;
    }
    if (!warmup)
      result[`${id}_completion`] = {
        executor: 'shared-iterations',
        exec: workflow.complete,
        vus: 1,
        iterations: config.completions,
        startTime: `${start}s`,
        maxDuration: '30s',
        tags: { workflow: id, phase: 'completion' },
      };
  }
  return result;
}
