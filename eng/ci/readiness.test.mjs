import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import test from 'node:test';
import ts from 'typescript';

function violations(path, source) {
  const file = ts.createSourceFile(path, source, ts.ScriptTarget.Latest, true);
  const failures = [];
  const visit = (node) => {
    if (ts.isCallExpression(node) && ts.isPropertyAccessExpression(node.expression)) {
      const method = node.expression.name.text;
      let reason;
      if (['toHaveURL', 'waitForURL'].includes(method))
        reason = 'Use expectScreen for navigation or expectAddress for address-only assertions';
      if (method === 'waitForLoadState' && node.arguments[0]?.text === 'networkidle')
        reason = 'Background requests are not a screen-readiness signal';
      const target = node.expression.expression;
      if (
        method === 'click' &&
        ts.isCallExpression(target) &&
        ts.isPropertyAccessExpression(target.expression) &&
        target.expression.name.text === 'getByRole' &&
        target.arguments[0]?.text === 'button' &&
        target.arguments[1] &&
        ts.isObjectLiteralExpression(target.arguments[1]) &&
        target.arguments[1].properties.some(
          (property) =>
            ts.isPropertyAssignment(property) &&
            property.name.getText(file) === 'name' &&
            ['Apps', 'Open navigation', 'Account menu'].includes(property.initializer.text),
        )
      )
        reason = 'Use openPopup so shared navigation is open before inspecting its contents';
      if (reason)
        failures.push(
          `${path}:${file.getLineAndCharacterOfPosition(node.getStart(file)).line + 1}: ${reason}`,
        );
    }
    ts.forEachChild(node, visit);
  };
  visit(file);
  return failures;
}

void test('readiness guard detects unsafe boundaries without matching comments or text', () => {
  assert.equal(
    violations(
      'example.ts',
      `
    await expect(page).toHaveURL('/record');
    await page.waitForURL('/record');
    await page.waitForLoadState('networkidle');
    await page.getByRole('button', { name: 'Apps' }).click();
  `,
    ).length,
    4,
  );
  assert.deepEqual(
    violations(
      'example.ts',
      `
    // await expect(page).toHaveURL('/record');
    const label = 'waitForTimeout';
    await expectScreen(page, '/record', page.getByRole('heading'));
    await expectAddress(page, '/record');
  `,
    ),
    [],
  );
});

void test('browser journeys use explicit navigation and popup boundaries', () => {
  const directory = resolve(import.meta.dirname, '../../tests/e2e');
  const failures = readdirSync(directory, { recursive: true })
    .filter((path) => path.endsWith('.ts') && path !== 'readiness.ts')
    .flatMap((path) => violations(path, readFileSync(resolve(directory, path), 'utf8')));
  assert.equal(failures.length, 0, failures.join('\n'));
});
