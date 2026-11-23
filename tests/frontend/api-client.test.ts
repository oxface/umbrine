import assert from 'node:assert/strict';
import { test } from 'node:test';
import { ApiError, createDataClient } from '../../packages/api-client/src/data-client.ts';

type ProfilePath = {
  '/profile/{id}': {
    get: {
      parameters: { path: { id: string } };
      responses: {
        200: { content: { 'application/json': { name: string } } };
      };
    };
    delete: {
      parameters: { path: { id: string } };
      responses: { 204: { content?: never } };
    };
  };
};

const route = '/profile/{id}';
const params = { path: { id: 'atlas' } };
const clientFor = (fetch: typeof globalThis.fetch) =>
  createDataClient<ProfilePath>({ baseUrl: 'https://portal.example.test', fetch }, (code) =>
    code ? `Problem: ${code}` : 'Request failed',
  );

void test('API methods return the typed body and expose raw response metadata on demand', async () => {
  const client = clientFor(async (request) => {
    assert.ok(request instanceof Request);
    assert.equal(new URL(request.url).pathname, '/profile/atlas');
    return Response.json({ name: 'Atlas' }, { headers: { ETag: '"revision-2"' } });
  });

  const profile = await client.GET(route, { params });
  assert.equal(profile.name, 'Atlas');
  const { data, response } = await client.raw.GET(route, { params });
  assert.deepEqual(data, profile);
  assert.equal(response.headers.get('ETag'), '"revision-2"');
});

void test('API methods keep a successful 204 empty', async () => {
  const client = clientFor(async () => new Response(null, { status: 204 }));
  assert.equal(await client.DELETE(route, { params }), undefined);
});

void test('HTTP problem middleware preserves the status, problem code and translated message', async () => {
  const client = clientFor(async () =>
    Response.json({ type: 'urn:umbrine:problem:access.denied' }, { status: 403 }),
  );

  await assert.rejects(client.GET(route, { params }), (error) => {
    assert.ok(error instanceof ApiError);
    assert.equal(error.status, 403);
    assert.equal(error.code, 'access.denied');
    assert.equal(error.message, 'Problem: access.denied');
    return true;
  });
});

void test('HTTP problem middleware handles non-JSON responses and preserves transport failures', async () => {
  const unavailable = clientFor(async () => new Response('Proxy unavailable', { status: 503 }));
  await assert.rejects(unavailable.GET(route, { params }), {
    status: 503,
    message: 'Request failed',
    code: undefined,
  });

  const networkFailure = new TypeError('Network unavailable');
  const offline = clientFor(async () => {
    throw networkFailure;
  });
  await assert.rejects(offline.GET(route, { params }), (error) => error === networkFailure);
});

void test('API methods also normalize errors supplied by request middleware', async () => {
  const client = clientFor(async () => {
    throw new Error('The request middleware should supply the response.');
  });
  client.use({
    onRequest: () => Response.json({ type: 'urn:umbrine:problem:access.denied' }, { status: 403 }),
  });

  await assert.rejects(client.GET(route, { params }), {
    status: 403,
    message: 'Problem: access.denied',
    code: 'access.denied',
  });
});
