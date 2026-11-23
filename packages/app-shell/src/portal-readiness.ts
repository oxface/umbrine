import { useCallback, useContext, useEffect, useState, useSyncExternalStore } from 'react';
import { MutationCache, notifyManager, QueryClientContext } from '@tanstack/react-query';

let snapshot = { jobs: 0, saved: false, message: '' };
const listeners = new Set<() => void>();
let expiry: ReturnType<typeof setTimeout> | undefined;
export const subscribePortalActivity = (listener: () => void) => {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
};
export const currentPortalActivity = () => snapshot;
function update(next: typeof snapshot) {
  snapshot = next;
  listeners.forEach((listener) => listener());
}
export function clearPortalSaved() {
  clearTimeout(expiry);
  update({ ...snapshot, saved: false, message: '' });
}
export function reportPortalSaved(message = '') {
  clearTimeout(expiry);
  update({ ...snapshot, saved: true, message });
  expiry = setTimeout(() => update({ ...snapshot, saved: false, message: '' }), 4000);
}
export async function runPortalActivity<T>(operation: () => Promise<T>, successMessage?: string) {
  clearPortalSaved();
  update({ ...snapshot, jobs: snapshot.jobs + 1 });
  try {
    const result = await operation();
    reportPortalSaved(successMessage);
    return result;
  } finally {
    update({ ...snapshot, jobs: snapshot.jobs - 1 });
  }
}

export function createPortalMutationCache(notifyError: (error: Error) => void) {
  const cache = new MutationCache({
    onMutate: () => clearPortalSaved(),
    onError: (error, _variables, _context, mutation) => {
      clearPortalSaved();
      if (mutation.meta?.errorDisplay !== 'inline') notifyError(error);
    },
  });
  // Success callbacks can await cache refreshes. Announce completion only when the
  // mutation actually settles, so the acknowledgement cannot expire while still saving.
  cache.subscribe((event) => {
    if (
      event.type === 'updated' &&
      event.action.type === 'success' &&
      event.mutation.options.meta?.activity !== 'work'
    )
      reportPortalSaved();
  });
  return cache;
}

/** Only active first reads block a screen; cached refreshes and prefetches do not. */
export function useInitialQueryCount() {
  const client = useContext(QueryClientContext);
  const subscribe = useCallback(
    (listener: () => void) => {
      return client?.getQueryCache().subscribe(notifyManager.batchCalls(listener)) ?? (() => {});
    },
    [client],
  );
  const read = useCallback(
    () =>
      client?.getQueryCache().findAll({
        type: 'active',
        predicate: (query) =>
          query.state.status === 'pending' && query.meta?.screenReadiness !== 'background',
      }).length ?? 0,
    [client],
  );
  return useSyncExternalStore(subscribe, read, read);
}

export function usePortalOpening(enabled: boolean, busy: boolean) {
  const [opening, setOpening] = useState(
    () => enabled && typeof document !== 'undefined' && !!document.getElementById('portal-startup'),
  );

  useEffect(() => {
    if (!opening || busy) return;

    // Give mounted observers and entry redirects a paint to register their first reads.
    let ready: number;
    const mounted = requestAnimationFrame(() => {
      ready = requestAnimationFrame(() => setOpening(false));
    });
    return () => {
      cancelAnimationFrame(mounted);
      cancelAnimationFrame(ready);
    };
  }, [opening, busy]);

  return opening;
}
