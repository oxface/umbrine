import assert from 'node:assert/strict';
import { api } from '../../../browser-review/session.mjs';
import { approveReview, prepareReview } from './review.js';

export const growthReviewPermissions = [
  'personnel.people.view',
  'personnel.people.manage',
  'personnel.people.assign-hr',
  'growth.framework.maintain',
  'growth.review.prepare',
  'growth.review.contribute',
  'growth.review.consolidate',
  'growth.review.approve',
];

export async function seedGrowthReviews({ base, prefix, actors, config }) {
  const path = prefix + '/growth/performance-reviews';
  const people = prefix + '/personnel/people';
  const request = (index) => (method, url, data) => api(actors[index], base, url, method, data);
  const owner = request(0);
  const userId = (index) => actors[index].session.user.id;
  const requirements = [];
  for (let index = 0; index < config.size.reviewSkills; index++) {
    const skills = prefix + '/growth/skills';
    let skill = await owner('POST', skills);
    const url = skills + '/' + skill.slug;
    skill = await owner('PUT', url + '/draft', {
      expectedVersion: skill.version,
      content: {
        name: `Review skill ${index + 1}`,
        description: 'A role-specific ability assessed from practical work.',
        sourceText: '',
        levels: [
          {
            key: 'applied',
            label: 'Applied',
            description: 'Demonstrates the ability in normal delivery work.',
            includesLowerLevels: true,
            lowerLevelExceptions: '',
            points: [
              {
                key: 'practice',
                description: 'Demonstrate the ability in practice.',
                requiredXp: null,
              },
              {
                key: 'verification',
                description: 'Explain how the result was verified.',
                requiredXp: null,
              },
            ],
          },
        ],
      },
    });
    const published = await owner('POST', url + '/publish', { expectedVersion: skill.version });
    requirements.push({
      skillSlug: skill.slug,
      revision: published.published.number,
      levelKey: 'applied',
    });
  }

  const profiles = prefix + '/growth/target-profiles';
  let profile = await owner('POST', profiles);
  const profilePath = profiles + '/' + profile.slug;
  const profileName = 'Delivery engineer';
  profile = await owner('PUT', profilePath + '/draft', {
    expectedVersion: profile.version,
    content: {
      name: profileName,
      description: 'Full synthetic role profile for review measurement.',
      sourceText: '',
      requirements,
    },
  });
  profile = await owner('POST', profilePath + '/publish', { expectedVersion: profile.version });
  const currentProfile = {
    slug: profile.slug,
    revision: profile.published.number,
    name: profileName,
  };
  const selections = requirements.map(({ skillSlug, revision, levelKey }) => ({
    skillSlug,
    revision,
    targetLevelKey: levelKey,
    pointKeys: [],
  }));

  const completions = [];
  const historicalCount = Math.max(config.completions, config.size.historicalRecords);
  for (let index = 0; index < historicalCount; index++) {
    const item = await createSubject('Review history ' + (index + 1), index);
    const prior = await initiate(item);
    const closed = await approveReview(
      request(item.hrIndex),
      request(item.assessorIndex),
      path + '/' + prior.id,
      prior,
    );
    assert.equal(closed.state, 'Closed');
    if (index < config.completions) {
      const draft = await request(item.hrIndex)('POST', path, { personSlug: item.slug });
      completions.push({ ...item, id: draft.id, priorId: closed.id, draft });
    }
  }

  const slots = [];
  for (let index = 0; index < config.slots; index++) {
    const item = await createSubject('Review load ' + (index + 1), index);
    const initiated = await initiate(item);
    const review = await request(item.assessorIndex)('GET', path + '/' + initiated.id);
    const [participant] = review.participants;
    slots.push({
      ...item,
      id: review.id,
      participantId: participant.id,
      version: participant.version,
    });
  }

  return {
    path,
    people,
    profile: currentProfile,
    selections,
    completions,
    slots,
    userIds: actors.map((actor) => actor.session.user.id),
    dataset: {
      profileSkills: selections.length,
      pointsPerSkill: 2,
      priorApprovedReviews: historicalCount,
      activeReviews: slots.length,
      draftsForCompletion: completions.length,
    },
  };

  async function createSubject(displayName, index) {
    const assessorIndex = index % actors.length;
    const hrIndex = (assessorIndex + 1) % actors.length;
    let person = await owner('POST', people, { displayName, contactEmail: null });
    const personPath = people + '/' + person.slug;
    person = await owner('POST', personPath + '/apply', { expectedVersion: person.version });
    await owner('PUT', personPath + '/responsible-hr', {
      expectedVersion: person.version,
      userId: userId(hrIndex),
      isAssigned: true,
    });
    return { slug: person.slug, assessorIndex, hrIndex };
  }

  async function initiate(item) {
    const hr = request(item.hrIndex);
    const review = await hr('POST', path, { personSlug: item.slug });
    const url = path + '/' + review.id;
    const prepared = await prepareReview(
      hr,
      url,
      review,
      currentProfile,
      selections,
      userId(item.hrIndex),
      userId(item.assessorIndex),
    );
    return hr('POST', url + '/initiate', { expectedVersion: prepared.version });
  }
}

export async function verifyGrowthReviews({ base, actors, config, fixture, saves }) {
  let updated = 0;
  let persistedSaves = 0;
  const authors = new Set();
  for (const item of fixture.slots) {
    const review = await api(actors[item.assessorIndex], base, fixture.path + '/' + item.id);
    const participant = review.participants.find((entry) => entry.id === item.participantId);
    assert.equal(review.state, 'Assessing');
    const count = participant.version - item.version;
    persistedSaves += count;
    if (count === 0) continue;
    const draft = review.contributions.find((entry) => entry.participantId === item.participantId);
    assert.equal(draft.version, participant.version);
    assert.equal(draft.submittedAt, null);
    assert(
      draft.content.overallConclusion.startsWith('Review load author ' + item.assessorIndex + ' '),
    );
    assert.equal(draft.content.skills.length, fixture.selections.length);
    updated++;
    authors.add(item.assessorIndex);
  }
  assert(updated >= Math.max(config.authors, config.maxVusPerWorkflow));
  assert.equal(authors.size, config.authors);
  assert.equal(persistedSaves, saves, 'Every acknowledged assessment save must remain persisted.');

  for (const item of fixture.completions) {
    const hr = actors[item.hrIndex];
    const review = await api(hr, base, fixture.path + '/' + item.id);
    assert.equal(review.state, 'Closed');
    assert.equal(review.skills.length, fixture.selections.length);
    assert(review.sources.length > 0, 'Review initiation must retain permitted prior findings.');
    const standing = await api(hr, base, fixture.people + '/' + item.slug + '/skill-levels');
    assert.deepEqual(
      standing.map((skill) => skill.skillSlug).sort(),
      fixture.selections.map((skill) => skill.skillSlug).sort(),
    );
    assert(standing.every((skill) => skill.reviewId === item.id && !skill.isWithdrawn));
    assert.equal((await api(hr, base, fixture.path + '/' + item.priorId)).state, 'Closed');
  }

  return {
    passed: true,
    updatedAssessments: updated,
    authors: authors.size,
    persistedSaves,
    approvals: fixture.completions.length,
    confirmedSkillLevels: fixture.completions.length * fixture.selections.length,
    priorReviewsPreserved: true,
  };
}
