import { check, sleep } from 'k6';
import execution from 'k6/execution';
import { growthReviewSaves, send, slot, workflowFixture } from '../../http.js';
import { approveReview, findings, prepareReview } from './review.js';

export function growthReviews() {
  const fixture = workflowFixture('growth-reviews');
  const item = slot(fixture);
  const request = (method, path, data, name) => send(item.assessorIndex, method, path, data, name);
  const list = request('GET', fixture.path + '?pageSize=25', undefined, 'reviews_list');
  check(list, {
    'growth: scoped review list is populated and paged': (value) =>
      value.totalCount > 0 && value.items.length > 0 && value.items.length <= 25,
  });
  const path = fixture.path + '/' + item.id;
  const review = request('GET', path, undefined, 'reviews_detail');
  const participant = review.participants.find((entry) => entry.id === item.participantId);
  const conclusion =
    `Review load author ${item.assessorIndex} ${execution.scenario.name} ` +
    `${execution.vu.idInTest} ${execution.scenario.iterationInTest}`;
  const saved = request(
    'PUT',
    path + '/participants/' + item.participantId + '/draft',
    { expectedVersion: participant.version, content: findings(review, conclusion) },
    'reviews_assessor_save',
  );
  if (
    check(saved, {
      'growth: assessment autosave retains the draft, review state and participant version': (
        value,
      ) => {
        const draft = value.contributions.find((entry) => entry.participantId === participant.id);
        return (
          value.state === 'Assessing' &&
          value.version === review.version &&
          draft?.version === participant.version + 1 &&
          draft.content.overallConclusion === conclusion &&
          draft.submittedAt === null
        );
      },
    })
  )
    growthReviewSaves.add(1);
  sleep(1);
}

export async function completeGrowthReviews() {
  const fixture = workflowFixture('growth-reviews');
  const item = fixture.completions[execution.scenario.iterationInTest];
  const hr = (method, path, data, name) => send(item.hrIndex, method, path, data, name);
  const assessor = (method, path, data, name) => send(item.assessorIndex, method, path, data, name);
  const path = fixture.path + '/' + item.id;
  const prepared = await prepareReview(
    hr,
    path,
    item.draft,
    fixture.profile,
    fixture.selections,
    fixture.userIds[item.hrIndex],
    fixture.userIds[item.assessorIndex],
  );
  const initiated = hr(
    'POST',
    path + '/initiate',
    { expectedVersion: prepared.version },
    'reviews_initiate',
  );
  check(initiated, {
    'growth: review starts with a full profile and prior sources': (value) =>
      value.state === 'Assessing' &&
      value.skills.length === fixture.selections.length &&
      value.sources.length > 0,
  });
  const approved = await approveReview(hr, assessor, path, initiated);
  check(approved, { 'growth: approval closes the review': (value) => value.state === 'Closed' });
  const standing = hr(
    'GET',
    fixture.people + '/' + item.slug + '/skill-levels',
    undefined,
    'reviews_confirmed_skills',
  );
  check(standing, {
    'growth: Personnel shows the approved levels from this review': (value) =>
      value.length === fixture.selections.length &&
      value.every((skill) => skill.reviewId === item.id && !skill.isWithdrawn),
  });
}
