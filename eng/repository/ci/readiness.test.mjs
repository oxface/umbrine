import assert from 'node:assert/strict';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import test from 'node:test';
import ts from 'typescript';

function violations(path, source) {
  const file = ts.createSourceFile(path, source, ts.ScriptTarget.Latest, true);
  const failures = [];
  const visit = (node) => {
    if (
      path.endsWith('.spec.ts') &&
      ts.isImportDeclaration(node) &&
      node.moduleSpecifier.text === '@playwright/test' &&
      node.importClause &&
      node.importClause.phaseModifier !== ts.SyntaxKind.TypeKeyword &&
      node.importClause.namedBindings &&
      ts.isNamedImports(node.importClause.namedBindings) &&
      node.importClause.namedBindings.elements.some(
        (element) => !element.isTypeOnly && element.name.text === 'test',
      )
    )
      failures.push(
        `${path}: Import test from the shared fixtures so failures retain UI diagnostics`,
      );
    if (ts.isCallExpression(node) && ts.isPropertyAccessExpression(node.expression)) {
      const method = node.expression.name.text;
      let reason;
      if (
        method === 'newContext' &&
        path !== 'fixtures.ts' &&
        path !== 'browser-environment.ts' &&
        path !== 'verify-environment.ts'
      )
        reason = 'Use newAppContext so actor contexts retain the same failure diagnostics';
      if (
        ['toBeVisible', 'toHaveText', 'toContainText'].includes(method) &&
        node.getText(file).includes('Draft saved') &&
        !node.expression.getText(file).includes('.not.')
      )
        reason = 'Use expectSaved for save completion instead of translated presentation text';
      if (['toHaveURL', 'waitForURL'].includes(method))
        reason = 'Use expectScreen for navigation or expectAddress for address-only assertions';
      if (method === 'waitForLoadState' && node.arguments[0]?.text === 'networkidle')
        reason = 'Background requests are not a screen-readiness signal';
      if (method === 'waitForTimeout')
        reason = 'Wait for the observable state or advance a controlled browser clock';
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
            ['Apps', 'Open navigation', 'Account menu', 'Create organization'].includes(
              property.initializer.text,
            ),
        )
      ) {
        const creation = target.arguments[1].properties.some(
          (property) =>
            ts.isPropertyAssignment(property) &&
            property.name.getText(file) === 'name' &&
            property.initializer.text === 'Create organization',
        );
        if (creation && path !== 'organizations.ts')
          reason =
            'Use createOrganization so its destination is ready before reading its address or controls';
        else if (!creation)
          reason = 'Use openPopup so shared navigation is open before inspecting its contents';
      }
      if (reason)
        failures.push(
          `${path}:${file.getLineAndCharacterOfPosition(node.getStart(file)).line + 1}: ${reason}`,
        );
    }
    if (
      ts.isPropertyAssignment(node) &&
      node.name.getText(file) === 'ignoreHTTPSErrors' &&
      node.initializer.kind === ts.SyntaxKind.TrueKeyword
    )
      failures.push(`${path}: Use the trusted development certificate for HTTPS`);
    if (
      (ts.isStringLiteralLike(node) || ts.isTemplateHead(node)) &&
      (node.text.startsWith('/@fs') || node.text.startsWith('/src/') || node.text === 'tsr-split')
    )
      failures.push(`${path}: Browser journeys run on built assets, not Vite dev-server URLs`);
    if (
      ts.isNewExpression(node) &&
      node.expression.getText(file) === 'URL' &&
      node.arguments?.[0] &&
      ts.isStringLiteral(node.arguments[0]) &&
      node.arguments[0].text.startsWith('.') &&
      node.arguments[1]?.getText(file) === 'import.meta.url'
    ) {
      const base = resolve(import.meta.dirname, '../../../tests/e2e', path);
      const target = resolve(dirname(base), node.arguments[0].text);
      if (!existsSync(target))
        failures.push(`${path}: file-relative runtime URL does not exist: ${target}`);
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
    await page.waitForTimeout(1000);
    await page.getByRole('button', { name: 'Apps' }).click();
    await page.getByRole('button', { name: 'Create organization' }).click();
    const moduleUrl = new URL('./missing-runtime-module.ts', import.meta.url);
    const entry = '/src/main.tsx';
    const module = \`/@fs\${sourcePath}\`;
    url.searchParams.has('tsr-split');
    const actor = await browser.newContext();
    const insecure = { ignoreHTTPSErrors: true };
    await expect(page.getByRole('status').filter({ hasText: 'Draft saved' })).toBeVisible();
  `,
    ).length,
    13,
  );
  assert.deepEqual(
    violations(
      'example.ts',
      `
    // await expect(page).toHaveURL('/record');
    const label = 'waitForTimeout';
    await expectScreen(page, '/record', page.getByRole('heading'));
    await expectAddress(page, '/record');
    await createOrganization(page, 'Workspace');
    const actor = await newAppContext(browser);
    await expectSaved(page);
    await expect(page.getByText('Draft saved')).not.toBeVisible();
    const moduleUrl = new URL('./timeouts.ts', import.meta.url);
  `,
    ),
    [],
  );
});

void test('journeys import the shared native fixture', () => {
  assert.equal(violations('example.spec.ts', "import { test } from '@playwright/test';").length, 1);
  assert.deepEqual(violations('example.spec.ts', "import { test } from '../fixtures';"), []);
});

void test('browser journeys use explicit navigation, save and diagnostic boundaries', () => {
  const directory = resolve(import.meta.dirname, '../../../tests/e2e');
  const failures = readdirSync(directory, { recursive: true })
    .filter((path) => path.endsWith('.ts') && path !== 'readiness.ts')
    .flatMap((path) => violations(path, readFileSync(resolve(directory, path), 'utf8')));
  assert.equal(failures.length, 0, failures.join('\n'));
});
