import { check, sleep } from 'k6';
import execution from 'k6/execution';
import { workflowFixture, slot, send, criteriaSaves } from '../../http.js';

export function criteriaAuthoring() {
  const fixture = workflowFixture('hiring-criteria');
  const item = slot(fixture);
  const request = (method, path, data, name) => send(item.actorIndex, method, path, data, name);
  const page = execution.scenario.iterationInTest % Math.ceil(fixture.publishedCount / 25);
  const list = request(
    'GET',
    `${fixture.path}?search=Performance&state=published&pageIndex=${page}&pageSize=25&sort=name`,
    undefined,
    'criteria_list',
  );
  check(list, {
    'criteria: filtered page contains expected records': (value) =>
      value.items.length === 25 &&
      value.totalCount === fixture.publishedCount &&
      value.items.every((row) => row.name.startsWith('Performance ')),
  });
  const draft = request('GET', `${fixture.path}/${item.slug}`, undefined, 'criteria_detail');
  const description = `Performance author ${item.actorIndex}, VU ${execution.vu.idInTest}, ${execution.scenario.name}, iteration ${execution.scenario.iterationInTest}.`;
  const saved = request(
    'PUT',
    `${fixture.path}/${item.slug}/draft`,
    {
      expectedVersion: draft.version,
      context: draft.draft.context,
      content: { ...draft.draft.content, description },
    },
    'criteria_save',
  );
  if (
    check(saved, {
      'criteria: autosave increments version and preserves text': (value) =>
        value.version === draft.version + 1 && value.draft.content.description === description,
    })
  )
    criteriaSaves.add(1);
  const history = request(
    'GET',
    `${fixture.path}/${fixture.historySlug}/history?pageIndex=1&pageSize=10`,
    undefined,
    'criteria_history',
  );
  check(history, {
    'criteria: retained history supports deeper pages': (value) =>
      value.items.length === Math.min(10, fixture.historyCount - 10) &&
      value.items.length > 0 &&
      value.totalCount === fixture.historyCount,
  });
  const revision = request(
    'GET',
    `${fixture.path}/${fixture.historySlug}/revisions/1`,
    undefined,
    'criteria_revision',
  );
  check(revision, {
    'criteria: original published rubric remains immutable': (value) =>
      value.content.description === fixture.originalDescription,
  });
  sleep(1);
}

export function publishCriteria() {
  const fixture = workflowFixture('hiring-criteria');
  const item = fixture.completions[execution.scenario.iterationInTest];
  const result = send(
    item.actorIndex,
    'POST',
    `${fixture.path}/${item.slug}/publish`,
    { expectedVersion: item.version },
    'criteria_publish',
  );
  check(result, {
    'criteria: publication closes draft': (value) =>
      value.draft === null && value.published?.number === 1,
  });
}
