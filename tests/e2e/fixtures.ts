import {
  test as base,
  type Browser,
  type BrowserContext,
  type Request,
  type TestInfo,
} from '@playwright/test';

export * from '@playwright/test';

type RequestState = {
  address: string;
  method: string;
  started: number;
  status?: number;
  finished?: number;
  failed?: boolean;
};
type UiState = {
  address: string;
  main: {
    route: string | null;
    state: string | null;
    pendingReads: string | null;
    busy: string | null;
  }[];
  saves: string[];
  activity: string[];
};
type Evidence = {
  started: number;
  contexts: number;
  views: { elapsed: number; context: number; state: UiState }[];
  requests: Map<Request, RequestState>;
  recent: RequestState[];
  browserEvents: {
    elapsed: number;
    context: number;
    kind: string;
    address: string;
  }[];
};
const evidence = new WeakMap<TestInfo, Evidence>();
function stateFor(info: TestInfo) {
  let value = evidence.get(info);
  if (!value) {
    value = {
      started: Date.now(),
      contexts: 0,
      views: [],
      requests: new Map(),
      recent: [],
      browserEvents: [],
    };
    evidence.set(info, value);
  }
  return value;
}
function address(value: string) {
  try {
    const url = new URL(value);
    // Diagnostics need routes, never auth query strings, invitation credentials or form values.
    return url.origin + url.pathname.replace(/(\/invitations\/)[^/]+/g, '$1<redacted>');
  } catch {
    return '<unavailable>';
  }
}
async function observe(context: BrowserContext, info: TestInfo) {
  const state = stateFor(info);
  const id = ++state.contexts;
  const browserEvent = (kind: string, location: string) => {
    state.browserEvents.push({
      elapsed: Date.now() - state.started,
      context: id,
      kind,
      address: address(location),
    });
    if (state.browserEvents.length > 50) state.browserEvents.shift();
  };
  // Console text and exception messages can contain account or form data.
  // Keep type and location here. Playwright owns the full failure trace.
  context.on('console', (message) => {
    const type = message.type();
    if (type === 'warning' || type === 'error')
      browserEvent(type, message.location().url || message.page()?.url() || '');
  });
  context.on('weberror', (error) => browserEvent('pageerror', error.page()?.url() ?? ''));
  context.on('request', (request) => {
    if (!new URL(request.url()).pathname.startsWith('/api/')) return;
    const entry = {
      address: address(request.url()),
      method: request.method(),
      started: Date.now() - state.started,
    };
    state.requests.set(request, entry);
    state.recent.push(entry);
    if (state.recent.length > 60) state.recent.shift();
  });
  context.on('response', (response) => {
    const entry = state.requests.get(response.request());
    if (entry) entry.status = response.status();
  });
  const finished = (request: Request, failed = false) => {
    const entry = state.requests.get(request);
    if (!entry) return;
    entry.finished = Date.now() - state.started;
    entry.failed = failed;
    state.requests.delete(request);
  };
  context.on('requestfinished', (request) => finished(request));
  context.on('requestfailed', (request) => finished(request, true));
  await context.exposeBinding('__umbrineRecordUiState', (_source, observation: UiState) => {
    observation.address = address(observation.address);
    for (const main of observation.main)
      if (main.route) main.route = address(new URL(main.route, observation.address).href);
    state.views.push({ elapsed: Date.now() - state.started, context: id, state: observation });
    if (state.views.length > 200) state.views.shift();
  });
  await context.addInitScript(() => {
    let previous = '';
    const record = () => {
      const state = {
        address: location.href,
        main: Array.from(document.querySelectorAll('main')).map((element) => ({
          route: element.getAttribute('data-route'),
          state: element.getAttribute('data-route-state'),
          pendingReads: element.getAttribute('data-pending-queries'),
          busy: element.getAttribute('aria-busy'),
        })),
        saves: Array.from(document.querySelectorAll('[data-save-state]')).map(
          (element) => element.getAttribute('data-save-state') ?? '',
        ),
        activity: Array.from(document.querySelectorAll('[role="status"][data-state]')).map(
          (element) => element.getAttribute('data-state') ?? '',
        ),
      };
      const next = JSON.stringify(state);
      if (next === previous) return;
      previous = next;
      const report = (
        window as typeof window & { __umbrineRecordUiState: (value: typeof state) => Promise<void> }
      ).__umbrineRecordUiState;
      void report(state).catch(() => {});
    };
    const start = () => {
      new MutationObserver(record).observe(document.documentElement, {
        subtree: true,
        childList: true,
        attributes: true,
        attributeFilter: [
          'aria-busy',
          'data-route',
          'data-route-state',
          'data-pending-queries',
          'data-save-state',
          'data-state',
        ],
      });
      record();
    };
    if (document.readyState === 'loading')
      document.addEventListener('DOMContentLoaded', start, { once: true });
    else start();
  });
}

export const test = base.extend<{ uiDiagnostics: void }>({
  context: async ({ context }, use, info) => {
    await observe(context, info);
    await use(context);
  },
  uiDiagnostics: [
    // Playwright requires an object pattern to identify fixture dependencies.
    // eslint-disable-next-line no-empty-pattern
    async ({}, use, info) => {
      await use();
      const state = evidence.get(info);
      if (state && info.status !== info.expectedStatus)
        await info.attach('ui-state', {
          body: JSON.stringify(
            {
              views: state.views,
              pendingRequests: [...state.requests.values()],
              recentRequests: state.recent,
              browserEvents: state.browserEvents,
            },
            null,
            2,
          ),
          contentType: 'application/json',
        });
      evidence.delete(info);
    },
    { auto: true },
  ],
});

/** Actor contexts receive the same diagnostics as the default Playwright context. */
export async function newAppContext(
  browser: Browser,
  options?: Parameters<Browser['newContext']>[0],
) {
  const context = await browser.newContext(options);
  await observe(context, test.info());
  return context;
}
