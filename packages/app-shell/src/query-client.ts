import './query-meta';
import { createPortalMutationCache } from './portal-readiness';
import { QueryCache, QueryClient } from '@tanstack/react-query';
import { notifyRequestError } from '@umbrine/ui/components/notifications';

// Forms opt into inline errors, preserving validation/conflict recovery beside the failed action.
// Everything else has a consistent fallback, including failures in permission-only queries.
export function createPortalQueryClient() {
  // Keep refusals for this client even after a query is removed: a delayed mutation callback
  // can recreate the same key. Only a successful read restores admission for that identity.
  const refusedReads = new Map<string, { error: Error; errorUpdatedAt: number }>();
  const queryCache = new QueryCache({
    onError: (error, query) => {
      const status = 'status' in error ? error.status : undefined;
      const refused =
        typeof status === 'number' &&
        status >= 400 &&
        status < 500 &&
        status !== 408 &&
        status !== 429;
      if (refused || refusedReads.has(query.queryHash)) {
        refusedReads.set(query.queryHash, { error, errorUpdatedAt: query.state.errorUpdatedAt });
        // Preserve the native error and retry lifecycle while discarding inaccessible data.
        if (query.state.data !== undefined) query.setState({ data: undefined, dataUpdatedAt: 0 });
      }

      if (query.meta?.errorDisplay !== 'inline') notifyRequestError(error);
    },
  });
  queryCache.subscribe((event) => {
    if (event.type !== 'added' && event.type !== 'updated') return;
    const { query } = event;
    if (event.type === 'updated' && event.action.type === 'success' && !event.action.manual) {
      refusedReads.delete(query.queryHash);
      return;
    }

    const refused = refusedReads.get(query.queryHash);
    if (refused && (query.state.data !== undefined || query.state.status === 'success')) {
      // setQueryData acknowledges a write; it does not prove that a refused read is authorized.
      // The synchronous update stays in Query's notification batch, before React can remount it.
      query.setState({
        data: undefined,
        dataUpdatedAt: 0,
        error: refused.error,
        errorUpdatedAt: refused.errorUpdatedAt,
        status: 'error',
      });
    }
  });

  return new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    queryCache,
    mutationCache: createPortalMutationCache(notifyRequestError),
  });
}
