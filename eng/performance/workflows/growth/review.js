export async function prepareReview(
  request,
  path,
  review,
  profile,
  skills,
  hrUserId,
  assessorUserId,
) {
  return request(
    'PUT',
    path + '/preparation',
    {
      expectedVersion: review.version,
      content: {
        ...review.preparation,
        currentProfile: profile,
        consolidatorUserId: hrUserId,
        approverUserId: hrUserId,
        stages: [
          {
            key: 'assessment',
            name: 'Independent assessment',
            participants: [{ userId: assessorUserId, required: true }],
          },
        ],
        skills,
      },
    },
    'reviews_prepare',
  );
}

export function findings(review, overallConclusion, levelDecision = 'Retain') {
  return {
    overallConclusion,
    skills: review.skills.map((skill) => ({
      skillSlug: skill.skillSlug,
      outcome: 'Demonstrated',
      levelKey: skill.targetLevelKey,
      narrative: 'Observed the expected work and reviewed concrete supporting evidence.',
      assessedPointKeys: ['practice', 'verification'],
      deferralReason: '',
      levelDecision,
    })),
  };
}

export async function approveReview(hr, assessor, path, review) {
  const assessment = await assessor('GET', path, undefined, 'reviews_completion_assessor_detail');
  const [participant] = assessment.participants;
  const contribution = path + '/participants/' + participant.id;
  const saved = await assessor(
    'PUT',
    contribution + '/draft',
    {
      expectedVersion: participant.version,
      content: findings(review, 'The assessor observed the required evidence.'),
    },
    'reviews_completion_assessor_save',
  );
  await assessor(
    'POST',
    contribution + '/submit',
    { expectedReviewVersion: saved.version, expectedVersion: saved.participants[0].version },
    'reviews_assessor_submit',
  );
  const submitted = await hr('GET', path, undefined, 'reviews_completion_hr_detail');
  const consolidated = await hr(
    'PUT',
    path + '/consolidation',
    {
      expectedReviewVersion: submitted.version,
      expectedVersion: submitted.consolidation.version,
      content: findings(review, 'The review confirmed the full role profile.', 'Confirm'),
    },
    'reviews_consolidate',
  );
  const awaitingApproval = await hr(
    'POST',
    path + '/consolidation/submit',
    {
      expectedReviewVersion: consolidated.version,
      expectedVersion: consolidated.consolidation.version,
    },
    'reviews_consolidation_submit',
  );
  return hr(
    'POST',
    path + '/decision',
    {
      expectedVersion: awaitingApproval.version,
      consolidationVersion: awaitingApproval.consolidation.version,
      approve: true,
      reason: '',
    },
    'reviews_approve',
  );
}
