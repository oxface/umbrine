import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Window } from 'happy-dom';
import { createDataClient } from '../../packages/api-client/src/data-client.ts';
import { exportFileName, saveFile } from '../../packages/ui/src/lib/save-file.ts';

type ExportPath = {
  '/export': {
    post: { responses: { 200: { content: { 'text/csv': string } } } };
  };
};

void test('An export is named by its dataset and UTC date', () => {
  const localNewYear = new Date('2027-01-01T01:00:00+02:00');
  assert.equal(exportFileName('people', localNewYear), 'umbrine-people-2026-12-31.csv');
});

void test('A saved export keeps its byte order mark, name and content', async (context) => {
  const window = new Window({ url: 'https://portal.example.test' });
  context.after(() => window.close());
  context.mock.timers.enable({ apis: ['setTimeout'] });
  const previous = globalThis.document;
  globalThis.document = window.document as unknown as Document;
  context.after(() => {
    globalThis.document = previous;
  });
  const downloads: { name: string; href: string }[] = [];
  context.mock.method(
    window.HTMLAnchorElement.prototype,
    'click',
    function (this: { download: string; href: string }) {
      downloads.push({ name: this.download, href: this.href });
    },
  );
  let saved: Blob | undefined;
  context.mock.method(URL, 'createObjectURL', (content: Blob) => {
    saved = content;
    return 'blob:export';
  });
  const revoke = context.mock.method(URL, 'revokeObjectURL', () => {});

  const csv = '\uFEFFperson_id\r\n';
  const client = createDataClient<ExportPath>(
    { baseUrl: 'https://portal.example.test', fetch: async () => new Response(csv) },
    () => 'Request failed',
  );
  saveFile(await client.POST('/export', { parseAs: 'blob' }), 'umbrine-people-2026-12-31.csv');

  assert.deepEqual(downloads, [{ name: 'umbrine-people-2026-12-31.csv', href: 'blob:export' }]);
  assert.deepEqual(Buffer.from(await saved!.arrayBuffer()), Buffer.from(csv));
  assert.equal(revoke.mock.callCount(), 0);
  context.mock.timers.tick(60_000);
  assert.equal(revoke.mock.callCount(), 1);
});
