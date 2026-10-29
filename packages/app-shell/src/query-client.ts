import './query-meta';
import { clearPortalSaved, reportPortalSaved } from './portal-activity';
import { MutationCache, QueryCache, QueryClient } from '@tanstack/react-query';
import { notifyRequestError } from '@umbrine/ui/components/notifications';

// Forms opt into inline errors, preserving validation/conflict recovery beside the failed action.
// Everything else has a consistent fallback, including failures in permission-only queries.
export function createPortalQueryClient() {
  return new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
    queryCache: new QueryCache({
      onError: (error, query) => {
        if (query.meta?.errorDisplay !== 'inline') notifyRequestError(error);
      },
    }),
    mutationCache: new MutationCache({
      onMutate: () => clearPortalSaved(),
      onSuccess: (_data, _variables, _context, mutation) => {
        if (mutation.meta?.activity !== 'work') reportPortalSaved();
      },
      onError: (error, _variables, _context, mutation) => {
        clearPortalSaved();
        if (mutation.meta?.errorDisplay !== 'inline') notifyRequestError(error);
      },
    }),
  });
}
