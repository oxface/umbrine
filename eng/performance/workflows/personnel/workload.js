import { check, sleep } from 'k6';
import execution from 'k6/execution';
import { workflowFixture, slot, send, peopleSaves } from '../../http.js';

export function personnelProfiles() {
  const fixture = workflowFixture('personnel-profiles');
  const item = slot(fixture);
  const request = (method, path, data, name) => send(item.actorIndex, method, path, data, name);
  // This endpoint currently returns the complete directory; deliberately measure its real shape.
  const list = request('GET', fixture.path, undefined, 'people_list');
  check(list, {
    'personnel: directory includes every seeded person': (value) =>
      value.length === fixture.totalCount,
  });
  const person = request('GET', `${fixture.path}/${item.slug}`, undefined, 'people_detail');
  const email = `author-${item.actorIndex}-vu-${execution.vu.idInTest}-iteration-${execution.scenario.iterationInTest}-${execution.scenario.name.replaceAll('_', '-')}@example.test`;
  const saved = request(
    'PUT',
    `${fixture.path}/${item.slug}/draft`,
    { expectedVersion: person.version, profile: { ...person.draft, contactEmail: email } },
    'people_save',
  );
  if (
    check(saved, {
      'personnel: autosave persists draft without applying profile': (value) =>
        value.version === person.version + 1 &&
        value.draft.contactEmail === email &&
        value.recorded.contactEmail === item.recorded.contactEmail,
    })
  )
    peopleSaves.add(1);
  const history = request(
    'GET',
    `${fixture.path}/${fixture.historySlug}/history`,
    undefined,
    'people_history',
  );
  check(history, {
    'personnel: retained history remains available': (value) =>
      value.length === fixture.historyCount,
  });
  sleep(1);
}

export function applyProfiles() {
  const fixture = workflowFixture('personnel-profiles');
  const item = fixture.completions[execution.scenario.iterationInTest];
  const result = send(
    item.actorIndex,
    'POST',
    `${fixture.path}/${item.slug}/apply`,
    { expectedVersion: item.version },
    'people_apply',
  );
  check(result, {
    'personnel: Apply records saved profile': (value) =>
      value.version === item.version + 1 && value.recorded.contactEmail === item.draft.contactEmail,
  });
}
