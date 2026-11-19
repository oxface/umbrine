import http from 'k6/http';
import { check, fail, sleep } from 'k6';
import execution from 'k6/execution';
import { Counter, Trend } from 'k6/metrics';

const fixture = JSON.parse(open(__ENV.UMBRINE_PERFORMANCE_FIXTURE));
export const config = fixture.config;
export const origin = __ENV.UMBRINE_PERFORMANCE_ORIGIN;
if (!origin?.startsWith('https://')) throw new Error('k6 requires the Aspire HTTPS API endpoint.');
export const host = fixture.host;
export function workflowFixture(id) {
  return fixture.workflows[id];
}
const names = [
  'criteria_list',
  'criteria_detail',
  'criteria_save',
  'criteria_history',
  'criteria_revision',
  'criteria_publish',
  'people_list',
  'people_detail',
  'people_save',
  'people_history',
  'people_apply',
  'reviews_list',
  'reviews_detail',
  'reviews_assessor_save',
  'reviews_prepare',
  'reviews_initiate',
  'reviews_completion_assessor_detail',
  'reviews_completion_assessor_save',
  'reviews_completion_hr_detail',
  'reviews_assessor_submit',
  'reviews_consolidate',
  'reviews_consolidation_submit',
  'reviews_approve',
  'reviews_confirmed_skills',
];
const timings = Object.fromEntries(
  names.map((name) => [name, new Trend(`operation_${name}`, true)]),
);
export const criteriaSaves = new Counter('committed_criteria_saves');
export const peopleSaves = new Counter('committed_people_saves');
export const growthReviewSaves = new Counter('committed_review_assessment_saves');

export function slot(workflow) {
  const item = workflow.slots[execution.vu.idInTest - 1];
  if (!item) fail('No independent record was allocated for this VU.');
  return item;
}
export function send(actorIndex, method, path, data, name) {
  const actor = fixture.actors[actorIndex];
  const response = http.request(
    method,
    `${origin}${path}`,
    data === undefined ? null : JSON.stringify(data),
    {
      redirects: 0,
      timeout: '10s',
      headers: {
        Host: fixture.host,
        Cookie: actor.cookie,
        'X-CSRF-TOKEN': actor.csrfToken,
        'Content-Type': 'application/json',
      },
      tags: { name },
    },
  );
  timings[name].add(response.timings.duration);
  if (
    !check(response, {
      [`${name}: successful response`]: (value) => value.status >= 200 && value.status < 300,
    })
  ) {
    // Failed requests must not turn paced workflows into an unbounded error/logging loop.
    sleep(1);
    fail(
      `${name} returned HTTP ${response.status} (transport ${response.error_code}: ${response.error ?? 'none'}).`,
    );
  }
  return response.json();
}
