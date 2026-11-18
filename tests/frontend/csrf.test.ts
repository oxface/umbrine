import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createCsrfMiddleware } from '../../packages/api-client/src/csrf.ts';

const origin = 'https://portal.example.test';
type CsrfMiddleware = ReturnType<typeof createCsrfMiddleware>;
type RequestContext = Parameters<NonNullable<CsrfMiddleware['onRequest']>>[0];

async function prepare(middleware: CsrfMiddleware, method: string, url = `${origin}/api/records`) {
  const request = new Request(url, { method });
  assert.ok(middleware.onRequest);
  const prepared = await middleware.onRequest({ request } as RequestContext);
  assert.ok(prepared === undefined || prepared instanceof Request);
  return prepared ?? request;
}

void test('CSRF middleware attaches the current token to same-origin writes', async () => {
  const middleware = createCsrfMiddleware(async () => 'request-proof', origin);
  for (const method of ['POST', 'PUT', 'PATCH', 'DELETE']) {
    const request = await prepare(middleware, method);
    assert.equal(request.headers.get('X-CSRF-TOKEN'), 'request-proof');
  }
});

void test('CSRF middleware leaves safe methods independent of the session source', async () => {
  const middleware = createCsrfMiddleware(async () => {
    throw new Error('A read must not request a token.');
  }, origin);
  for (const method of ['GET', 'HEAD', 'OPTIONS']) {
    const request = await prepare(middleware, method);
    assert.equal(request.headers.has('X-CSRF-TOKEN'), false);
  }
});

void test('CSRF middleware does not disclose tokens to another origin', async () => {
  const middleware = createCsrfMiddleware(async () => {
    throw new Error('A foreign origin must not request a token.');
  }, origin);
  for (const url of [
    'https://portal.example.test:9443/api/records',
    'http://portal.example.test/api/records',
    'https://portal.example.test.attacker.test/api/records',
  ]) {
    const request = await prepare(middleware, 'POST', url);
    assert.equal(request.headers.has('X-CSRF-TOKEN'), false);
  }
});

void test('CSRF middleware reads refreshed tokens and keeps portal sources isolated', async () => {
  let customerToken = 'customer-first';
  const customer = createCsrfMiddleware(async () => customerToken, origin);
  const staff = createCsrfMiddleware(async () => 'staff-only', origin);
  assert.equal((await prepare(customer, 'POST')).headers.get('X-CSRF-TOKEN'), 'customer-first');
  customerToken = 'customer-refreshed';
  assert.equal((await prepare(customer, 'POST')).headers.get('X-CSRF-TOKEN'), 'customer-refreshed');
  assert.equal((await prepare(staff, 'POST')).headers.get('X-CSRF-TOKEN'), 'staff-only');
});

void test('CSRF middleware rejects a write when the token source fails without retrying', async () => {
  let calls = 0;
  const failure = new Error('Session unavailable');
  const middleware = createCsrfMiddleware(async () => {
    calls++;
    throw failure;
  }, origin);
  await assert.rejects(() => prepare(middleware, 'POST'), failure);
  assert.equal(calls, 1);
});

void test('CSRF middleware rejects missing request proof', async () => {
  const middleware = createCsrfMiddleware(async () => '', origin);
  await assert.rejects(() => prepare(middleware, 'POST'), /No antiforgery request token/);
});
