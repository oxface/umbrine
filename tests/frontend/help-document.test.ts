import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import ts from 'typescript';
import { helpDestination } from '../../packages/app-shell/src/help-destination.ts';
import { createHelpArticles } from '../../packages/ui/src/lib/help-document.ts';

void test('help anchors retain explicit identities after renaming and distinguish repeated headings', () => {
  const original = createHelpArticles({
    example: '# Guide\n\nIntroduction.\n\n## First wording {#agreement}\n\n## Notes\n\n## Notes\n',
  })[0];
  const renamed = createHelpArticles({
    example: '# Guide\n\nIntroduction.\n\n## New wording {#agreement}\n',
  })[0];
  assert.equal(original.headings[0].id, renamed.headings[0].id);
  assert.equal(original.headings[0].text, 'First wording');
  assert.deepEqual(
    original.headings.map((heading) => heading.id),
    ['help-agreement', 'help-notes', 'help-notes-2'],
  );
  assert.equal(original.description, 'Introduction.');
  assert.throws(
    () => createHelpArticles({ bad: '# Guide\n\n## One {#same}\n\n## Two {#same}\n' }),
    /Duplicate help section/,
  );
});

void test('help headings use parsed Markdown text and keep non-Latin headings navigable', () => {
  const [article] = createHelpArticles({
    guide:
      '# A **useful** guide\n\n## Read `code` and [links](https://example.com) {#reading}\n\n## Розвиток\n\n## ~~Old~~ wording\n',
  });
  assert.equal(article.title, 'A useful guide');
  assert.equal(article.headings[0].text, 'Read code and links');
  assert.equal(article.headings[1].id, 'help-розвиток');
  assert.equal(article.headings[2].id, 'help-old-wording');
  assert.equal(article.headings[2].text, 'Old wording');
});

void test('global help destinations keep organization and account state out of their URLs', () => {
  const environment = { VITE_HELP_ORIGIN: 'https://help.example/' };
  assert.equal(helpDestination(environment), 'https://help.example/');
  assert.equal(
    helpDestination(environment, 'growth/planning', 'baseline'),
    'https://help.example/growth/planning#help-baseline',
  );
  assert.equal(helpDestination({}, 'growth/planning'), undefined);
  assert.equal(
    helpDestination(environment, 'growth/planning', 'Розвиток'),
    'https://help.example/growth/planning#help-' + encodeURIComponent('Розвиток'),
  );
});

void test('global help links and contextual controls target existing articles and sections', () => {
  const directory = new URL('../../apps/help/src/features/help/content/en/', import.meta.url);
  const articles = createHelpArticles(
    Object.fromEntries(
      readdirSync(directory, { recursive: true, encoding: 'utf8' })
        .filter((name) => name.endsWith('.md'))
        .map((name) => [name.slice(0, -3), readFileSync(new URL(name, directory), 'utf8')]),
    ),
  );
  const check = (id: string, section?: string) => {
    const target = articles.find((article) => article.id === id);
    assert.ok(target, `Missing help article: ${id}`);
    if (section)
      assert.ok(
        target.headings.some((heading) => heading.id === section),
        `Missing help section: ${id}#${section}`,
      );
  };
  for (const article of articles) {
    for (const [, href] of article.source.matchAll(/\]\(([^)]+)\)/g)) {
      const link = new URL(href, `https://help.example/${article.id}`);
      if (link.origin === 'https://help.example')
        check(link.pathname.slice(1), link.hash.slice(1) || undefined);
    }
  }
  const apps = new URL('../../apps/', import.meta.url);
  for (const app of readdirSync(apps, { withFileTypes: true }).filter((entry) =>
    entry.isDirectory(),
  )) {
    const sourceDirectory = new URL(app.name + '/src/', apps);
    if (!existsSync(sourceDirectory)) continue;
    for (const file of readdirSync(sourceDirectory, { recursive: true, encoding: 'utf8' }).filter(
      (name) => name.endsWith('.tsx'),
    )) {
      const source = ts.createSourceFile(
        file,
        readFileSync(new URL(file, sourceDirectory), 'utf8'),
        ts.ScriptTarget.Latest,
        true,
        ts.ScriptKind.TSX,
      );
      const inspect = (node: ts.Node) => {
        if (ts.isJsxSelfClosingElement(node) && node.tagName.getText(source) === 'ContextHelp') {
          const attribute = (name: string) => {
            const prop = node.attributes.properties.find(
              (entry) => ts.isJsxAttribute(entry) && entry.name.getText(source) === name,
            );
            return prop &&
              ts.isJsxAttribute(prop) &&
              prop.initializer &&
              ts.isStringLiteral(prop.initializer)
              ? prop.initializer.text
              : undefined;
          };
          const id = attribute('article');
          const section = attribute('section');
          if (id) check(id, section ? `help-${section}` : undefined);
        }
        ts.forEachChild(node, inspect);
      };
      inspect(source);
    }
  }
});
