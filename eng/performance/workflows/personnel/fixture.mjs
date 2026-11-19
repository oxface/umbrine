import assert from 'node:assert/strict';
import { api } from '../../../browser-review/session.mjs';

export async function seedPersonnel({ base, prefix, actors, config }) {
  const owner = actors[0];
  const path = `${prefix}/personnel/people`;
  const existingPeople = (await api(owner, base, path)).length;
  let historySlug;
  for (let index = 0; index < config.size.people; index++) {
    let person = await create(`Performance Person ${index}`, true);
    if (index === 0) historySlug = person.slug;
    if (index >= config.size.historicalRecords) continue;
    for (let change = 0; change < config.size.draftChanges; change++) {
      person = await api(owner, base, `${path}/${person.slug}/draft`, 'PUT', {
        expectedVersion: person.version,
        profile: { ...person.draft, contactEmail: `history-${index}-${change}@example.test` },
      });
    }
  }
  const slots = [];
  for (let index = 0; index < config.slots; index++)
    slots.push({
      ...(await create(`Profile Editor ${index}`, true)),
      actorIndex: index % actors.length,
    });
  const completions = [];
  for (let index = 0; index < config.completions; index++)
    completions.push({
      ...(await create(`Profile Application ${index}`, false)),
      actorIndex: index % actors.length,
    });
  const history = await api(owner, base, `${path}/${historySlug}/history`);
  const seededPeople = config.size.people + slots.length + completions.length;
  return {
    path,
    slots,
    completions,
    historySlug,
    historyCount: history.length,
    totalCount: existingPeople + seededPeople,
    dataset: {
      people: seededPeople,
      directorySize: existingPeople + seededPeople,
      historicalRecords: config.size.historicalRecords,
      savedChangesPerHistoricalRecord: config.size.draftChanges,
      sampledAuditEntries: history.length,
    },
  };
  async function create(displayName, recorded) {
    let person = await api(owner, base, path, 'POST', {
      displayName,
      contactEmail: `${displayName.toLowerCase().replaceAll(' ', '-')}@example.test`,
    });
    if (recorded)
      person = await api(owner, base, `${path}/${person.slug}/apply`, 'POST', {
        expectedVersion: person.version,
      });
    return person;
  }
}

export async function verifyPersonnel({ base, actors, config, fixture, saves }) {
  let updated = 0;
  let persistedSaves = 0;
  const authors = new Set();
  for (const initial of fixture.slots) {
    const actor = actors[initial.actorIndex];
    const result = await api(actor, base, `${fixture.path}/${initial.slug}`);
    persistedSaves += result.version - initial.version;
    assert.deepEqual(
      result.recorded,
      initial.recorded,
      'Autosave must leave the recorded profile untouched.',
    );
    if (result.version === initial.version) continue;
    updated++;
    assert(result.draft.contactEmail.startsWith(`author-${initial.actorIndex}-vu-`));
    const history = await api(actor, base, `${fixture.path}/${initial.slug}/history`);
    assert.equal(history[0].action, 'person.draft-saved');
    assert.equal(history[0].actorId, actor.session.user.id);
    authors.add(initial.actorIndex);
  }
  assert(updated >= Math.max(config.authors, config.maxVusPerWorkflow));
  assert.equal(authors.size, config.authors);
  assert.equal(persistedSaves, saves, 'Every acknowledged autosave must remain persisted.');
  for (const initial of fixture.completions) {
    const actor = actors[initial.actorIndex];
    const result = await api(actor, base, `${fixture.path}/${initial.slug}`);
    assert.deepEqual(result.recorded, initial.draft);
    const history = await api(actor, base, `${fixture.path}/${initial.slug}/history`);
    assert.equal(history[0].action, 'person.profile-applied');
    assert.equal(history[0].actorId, actor.session.user.id);
  }
  return {
    passed: true,
    updatedDrafts: updated,
    authors: authors.size,
    persistedSaves,
    applications: fixture.completions.length,
    recordedProfilesPreserved: true,
    auditAttribution: true,
  };
}
