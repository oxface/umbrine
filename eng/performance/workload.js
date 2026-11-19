import { config } from './http.js';
import { scenarios } from './configuration.mjs';
export { criteriaAuthoring, publishCriteria } from './workflows/criteria/workload.js';
export { completeGrowthReviews, growthReviews } from './workflows/growth/workload.js';
export { personnelProfiles, applyProfiles } from './workflows/personnel/workload.js';

const selected = scenarios(config, __ENV.UMBRINE_PERFORMANCE_PHASE === 'warmup');
export const options = {
  systemTags: ['status', 'method', 'name', 'scenario', 'expected_response'],
  summaryTrendStats: ['avg', 'min', 'med', 'max', 'p(95)', 'p(99)'],
  scenarios: selected,
  thresholds: {
    http_req_failed: [{ threshold: 'rate==0', abortOnFail: true, delayAbortEval: '2s' }],
    checks: ['rate==1'],
    ...Object.fromEntries(
      Object.keys(selected).map((name) => [`iterations{scenario:${name}}`, ['count>0']]),
    ),
  },
};
export function handleSummary(data) {
  return { [__ENV.UMBRINE_PERFORMANCE_SUMMARY]: JSON.stringify(data, null, 2) };
}
