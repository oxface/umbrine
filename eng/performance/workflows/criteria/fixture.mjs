import assert from 'node:assert/strict';
import { api } from '../../../browser-review/session.mjs';

export async function seedCriteria({ base, prefix, actors, config }) {
  const owner = actors[0];
  const path = `${prefix}/hiring/criteria`;
  const published = [];
  for (let index = 0; index < config.size.criteria; index++) {
    let draft = await create(`Performance ${String(index).padStart(4, '0')}`);
    draft = await api(owner, base, `${path}/${draft.slug}/publish`, 'POST', {
      expectedVersion: draft.version,
    });
    published.push(draft);
    if (index < config.size.historicalRecords) {
      for (let revision = 2; revision <= config.size.revisions; revision++) {
        draft = await api(owner, base, `${path}/${draft.slug}/revise`, 'POST', {
          expectedVersion: draft.version,
        });
        for (let change = 0; change < config.size.draftChanges; change++) {
          draft = await api(owner, base, `${path}/${draft.slug}/draft`, 'PUT', {
            expectedVersion: draft.version,
            context: draft.draft.context,
            content: {
              ...draft.draft.content,
              description: `Synthetic revision ${revision}, saved change ${change}.`,
            },
          });
        }
        draft = await api(owner, base, `${path}/${draft.slug}/publish`, 'POST', {
          expectedVersion: draft.version,
        });
      }
    }
  }
  const slots = [];
  for (let index = 0; index < config.slots; index++)
    slots.push({ ...(await create(`Autosave ${index}`)), actorIndex: index % actors.length });
  const completions = [];
  for (let index = 0; index < config.completions; index++)
    completions.push({
      ...(await create(`Publication ${index}`)),
      actorIndex: index % actors.length,
    });
  const history = await api(owner, base, `${path}/${published[0].slug}/history?pageSize=1`);
  return {
    path,
    slots,
    completions,
    publishedCount: published.length,
    historySlug: published[0].slug,
    historyCount: history.totalCount,
    originalDescription: published[0].published.content.description,
    originalRevision: published[0].published,
    dataset: {
      criteria: published.length + slots.length + completions.length,
      initialPublishedRevisions:
        published.length + config.size.historicalRecords * (config.size.revisions - 1),
      historicalRecords: config.size.historicalRecords,
      revisionsPerHistoricalRecord: config.size.revisions,
      sampledAuditEntries: history.totalCount,
    },
  };

  async function create(name) {
    const draft = await api(owner, base, path, 'POST');
    return api(owner, base, `${path}/${draft.slug}/draft`, 'PUT', {
      expectedVersion: draft.version,
      context: 'Synthetic performance fixture, no candidate or company content.',
      content: {
        name,
        description: `Observable engineering behavior for ${name}.`,
        levels: draft.draft.content.levels.map((level) => ({
          ...level,
          description:
            `Demonstrates ${level.label} engineering behavior with concrete evidence. `.repeat(8),
        })),
      },
    });
  }
}

export async function verifyCriteria({ base, actors, config, fixture, saves }) {
  let updated = 0;
  let persistedSaves = 0;
  const authors = new Set();
  for (const initial of fixture.slots) {
    const actor = actors[initial.actorIndex];
    const result = await api(actor, base, `${fixture.path}/${initial.slug}`);
    persistedSaves += result.version - initial.version;
    if (result.version === initial.version) continue;
    updated++;
    assert(
      result.draft.content.description.startsWith(`Performance author ${initial.actorIndex}, `),
    );
    const history = await api(actor, base, `${fixture.path}/${initial.slug}/history?pageSize=1`);
    assert.equal(history.items[0].action, 'criterion.draft-saved');
    assert.equal(history.items[0].actorId, actor.session.user.id);
    assert.equal(
      history.totalCount,
      result.version,
      'Each accepted change must have its audit entry.',
    );
    authors.add(initial.actorIndex);
  }
  assert(updated >= Math.max(config.authors, config.maxVusPerWorkflow));
  assert.equal(authors.size, config.authors, 'All independent authors must have committed writes.');
  assert.equal(persistedSaves, saves, 'Every acknowledged autosave must remain persisted.');
  for (const initial of fixture.completions) {
    const actor = actors[initial.actorIndex];
    const result = await api(actor, base, `${fixture.path}/${initial.slug}`);
    assert.equal(result.draft, null);
    assert.equal(result.published.number, 1);
    assert.deepEqual(result.published.content, initial.draft.content);
    const history = await api(actor, base, `${fixture.path}/${initial.slug}/history?pageSize=1`);
    assert.equal(history.items[0].action, 'criterion.published');
    assert.equal(history.items[0].actorId, actor.session.user.id);
  }
  const original = await api(actors[0], base, `${fixture.path}/${fixture.historySlug}/revisions/1`);
  assert.deepEqual(original, fixture.originalRevision);
  return {
    passed: true,
    updatedDrafts: updated,
    authors: authors.size,
    persistedSaves,
    publications: fixture.completions.length,
    immutableRevision: true,
    auditAttribution: true,
  };
}
