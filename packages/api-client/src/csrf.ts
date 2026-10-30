import type { Middleware } from 'openapi-fetch';

// The session source belongs to the portal's QueryClient and authentication boundary.
export function createCsrfMiddleware(
  getToken: () => Promise<string>,
  origin = window.location.origin,
): Middleware {
  return {
    async onRequest({ request }) {
      if (['GET', 'HEAD', 'OPTIONS'].includes(request.method)) return;
      if (new URL(request.url).origin !== origin) return;

      const token = await getToken();
      if (!token) throw new Error('No antiforgery request token is available.');

      request.headers.set('X-CSRF-TOKEN', token);
      return request;
    },
  };
}
