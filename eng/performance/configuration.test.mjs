import assert from 'node:assert/strict';
import test from 'node:test';
import { configuration, scenarios } from './configuration.mjs';

await test('selectors reject unknown, duplicate and inherited names before fixture writes', () => {
  for (const workflows of [
    '',
    'all',
    'hiring-criteria',
    'personnel-profiles',
    'growth-reviews',
    'hiring-criteria,personnel-profiles',
  ])
    assert(configuration({ workflows }).workflows.length > 0);
  for (const workflows of [
    'hiring',
    'all,hiring-criteria',
    'hiring-criteria,hiring-criteria',
    'constructor',
    'hiring-criteria,',
  ])
    assert.throws(() => configuration({ workflows }));
  assert.throws(() => configuration({ profile: 'stress' }));
  assert.throws(() => configuration({ dataset: 'developer' }));
});

await test('scenario allocation keeps selected workflows and sizes independent VU records safely', () => {
  for (const profile of ['smoke', 'baseline', 'steady']) {
    for (const workflows of ['all', 'hiring-criteria', 'personnel-profiles', 'growth-reviews']) {
      const config = configuration({ profile, workflows });
      const selected = Object.values(scenarios(config));
      const allocated = selected.reduce((sum, scenario) => sum + scenario.vus, 0);
      assert.equal(config.slots, allocated);
      assert(
        config.slots >=
          Object.values(scenarios(config, true)).reduce((sum, scenario) => sum + scenario.vus, 0),
      );
      assert(selected.every((scenario) => config.workflows.includes(scenario.tags.workflow)));
      for (const id of config.workflows) {
        const own = selected.filter((scenario) => scenario.tags.workflow === id);
        let end = 0;
        for (const scenario of own) {
          assert(parseInt(scenario.startTime) >= end);
          end =
            parseInt(scenario.startTime) +
            parseInt(scenario.duration ?? scenario.maxDuration) +
            (scenario.gracefulStop ? parseInt(scenario.gracefulStop) : 0);
        }
      }
    }
  }
});
