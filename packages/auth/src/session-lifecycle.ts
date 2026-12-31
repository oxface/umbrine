import { useSyncExternalStore } from 'react';
import {
  hashKey,
  useQueryClient,
  type QueryClient,
  type QueryKey,
  type QueryState,
} from '@tanstack/react-query';
import { ApiError } from '@umbrine/api-client';

// Lifecycle signals exchanged by the open documents of one portal. A BroadcastChannel only
// reaches documents of the same origin: portals served from another origin (including another
// localhost port that shares the cookie) learn about the change when they revalidate.
export type SessionSignal = { type: 'signed-out' } | { type: 'signed-in'; identity: string };

export type SessionChannel = {
  postMessage(signal: SessionSignal): void;
  addEventListener(type: 'message', listener: (event: { data: unknown }) => void): void;
  close(): void;
};

// The browser environment a portal document binds to. Tests replace it with a driven channel.
export type SessionEnvironment = {
  createChannel?: (name: string) => SessionChannel | undefined;
  view?: Window;
};

type SessionLifecycle = {
  readonly held: boolean;
  subscribe: (listener: () => void) => () => void;
  announceSignOut: () => void;
};

const lifecycles = new WeakMap<QueryClient, SessionLifecycle>();

function openBroadcastChannel(name: string) {
  return typeof BroadcastChannel === 'undefined'
    ? undefined
    : (new BroadcastChannel(name) as SessionChannel);
}

// Matches the shells and the portal QueryClient: timeouts and throttling are transient.
function isRefusal(error: unknown) {
  const status =
    typeof error === 'object' && error !== null && 'status' in error ? error.status : undefined;

  return (
    typeof status === 'number' && status >= 400 && status < 500 && status !== 408 && status !== 429
  );
}

function isSignal(value: unknown): value is SessionSignal {
  if (typeof value !== 'object' || value === null || !('type' in value)) return false;

  return (
    value.type === 'signed-out' ||
    (value.type === 'signed-in' && 'identity' in value && typeof value.identity === 'string')
  );
}

/**
 * Binds a portal's protected client state to its cookie session for the lifetime of the
 * document. Ending, replacing or refusing the session removes every other cached query and
 * mutation result. Sign-out and identity signals from other documents of the same portal end
 * this document's session at once. A document restored from the back/forward cache or resumed
 * after being frozen holds its authenticated content until the server confirms the session.
 * Configure once per QueryClient at startup; the returned function releases the binding.
 */
export function bindSessionLifecycle<TSession>(
  queryClient: QueryClient,
  {
    channelName,
    sessionKey,
    identify,
    createChannel = openBroadcastChannel,
    view = globalThis.window,
  }: SessionEnvironment & {
    channelName: string;
    sessionKey: QueryKey;
    identify: (session: TSession) => string;
  },
) {
  const sessionHash = hashKey(sessionKey);
  const listeners = new Set<() => void>();
  const channel = createChannel(channelName);
  const observe = (state?: QueryState<TSession>) => {
    // A transient failure keeps the confirmed identity; a refusal ends it even when the
    // QueryClient retains the previous response.
    if (state?.status === 'error') return isRefusal(state.error) ? undefined : identity;

    return state?.data === undefined ? undefined : identify(state.data);
  };
  let identity: string | undefined = undefined;
  identity = observe(queryClient.getQueryState<TSession>(sessionKey));
  let held = false;

  const setHeld = (value: boolean) => {
    if (held === value) return;

    held = value;
    for (const listener of listeners) listener();
  };
  const purgeProtectedState = () => {
    // Removal also cancels in-flight reads, so a late response cannot restore the snapshot.
    queryClient.removeQueries({ predicate: (query) => query.queryHash !== sessionHash });
    queryClient.getMutationCache().clear();
  };
  const endSession = () => {
    purgeProtectedState();
    const session = queryClient.getQueryCache().get(sessionHash);
    if (!session) return;

    // Another document ended the cookie session. Refetching now could overtake the sign-out
    // request, so this document records the refusal and revalidates on the next focus.
    session.reset();
    session.setState({
      status: 'error',
      fetchStatus: 'idle',
      error: new ApiError(401, 'The session ended in another window.'),
      errorUpdatedAt: Date.now(),
    });
  };
  const replaceSession = () => {
    purgeProtectedState();
    void queryClient.resetQueries({ queryKey: sessionKey, exact: true });
  };

  const unsubscribe = queryClient.getQueryCache().subscribe((event) => {
    if (event.query.queryHash !== sessionHash) return;

    if (event.type === 'updated' && event.action.type === 'success' && !event.action.manual) {
      setHeld(false);
    }

    if (event.type !== 'updated' && event.type !== 'removed') return;

    const next =
      event.type === 'removed' ? undefined : observe(event.query.state as QueryState<TSession>);
    if (next === identity) return;

    const previous = identity;
    identity = next;
    if (previous !== undefined) purgeProtectedState();

    if (next !== undefined) channel?.postMessage({ type: 'signed-in', identity: next });
    else if (previous !== undefined && event.query.state.status === 'error') {
      // The server already refuses this cookie, so other documents can end without a request.
      channel?.postMessage({ type: 'signed-out' });
    }
  });

  channel?.addEventListener('message', ({ data }) => {
    if (!isSignal(data) || identity === undefined) return;

    if (data.type === 'signed-out') endSession();
    else if (data.identity !== identity) replaceSession();
  });

  const resume = () => {
    setHeld(true);
    void queryClient.refetchQueries({ queryKey: sessionKey, exact: true });
  };
  const restore = (event: Event) => {
    if ('persisted' in event && event.persisted) resume();
  };
  view?.addEventListener('pageshow', restore);
  view?.document.addEventListener('resume', resume);

  lifecycles.set(queryClient, {
    get held() {
      return held;
    },
    subscribe: (listener) => {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    announceSignOut: () => channel?.postMessage({ type: 'signed-out' }),
  });

  return () => {
    lifecycles.delete(queryClient);
    unsubscribe();
    channel?.close();
    view?.removeEventListener('pageshow', restore);
    view?.document.removeEventListener('resume', resume);
  };
}

const notHeld = () => false;
const noSubscription = () => () => {};
const noAnnouncement = () => {};

// Shell state for the portal QueryClient's session: `held` hides authenticated content while a
// resumed document revalidates; `announceSignOut` tells the portal's other documents.
export function useSessionLifecycle() {
  const lifecycle = lifecycles.get(useQueryClient());
  const held = useSyncExternalStore(
    lifecycle?.subscribe ?? noSubscription,
    lifecycle ? () => lifecycle.held : notHeld,
  );

  return { held, announceSignOut: lifecycle?.announceSignOut ?? noAnnouncement };
}
