import assert from 'node:assert/strict';
import test from 'node:test';
import { hiringPermissions } from '../../apps/hiring/src/shared/access/hiring-permissions.ts';

void test('assessment format configuration depends only on its workflow grant', () => {
  assert.equal(
    hiringPermissions(['hiring.openings.review', 'hiring.interview-content.maintain'])
      .canConfigureInterviewReportFormat,
    false,
  );
  assert.equal(
    hiringPermissions(['hiring.interview-report-format.configure'])
      .canConfigureInterviewReportFormat,
    true,
  );
});

void test('case maintenance and decisions require candidate and Opening access', () => {
  const actions = ['hiring.considerations.maintain', 'hiring.considerations.decide'];
  for (const grants of [
    actions,
    [...actions, 'hiring.candidates.view'],
    [...actions, 'hiring.openings.view'],
  ]) {
    const access = hiringPermissions(grants);
    assert.equal(access.canMaintainConsiderations, false);
    assert.equal(access.canDecideConsiderations, false);
    assert.equal(access.canViewConsiderations, false);
  }
  for (const opening of ['view', 'maintain', 'review']) {
    const access = hiringPermissions([
      ...actions,
      'hiring.candidates.maintain',
      `hiring.openings.${opening}`,
    ]);
    assert.equal(access.canMaintainConsiderations, true);
    assert.equal(access.canDecideConsiderations, true);
    assert.equal(access.canViewConsiderations, true);
  }
});

void test('decision and view-all grants do not grant case visibility or maintenance', () => {
  const grants = [
    'hiring.candidates.view',
    'hiring.openings.view',
    'hiring.considerations.decide',
    'hiring.considerations.view-all',
  ];
  assert.equal(hiringPermissions(grants).canDecideConsiderations, false);
  assert.equal(
    hiringPermissions([...grants, 'hiring.considerations.view']).canDecideConsiderations,
    true,
  );
  assert.equal(
    hiringPermissions([...grants, 'hiring.considerations.view']).canMaintainConsiderations,
    false,
  );
});
