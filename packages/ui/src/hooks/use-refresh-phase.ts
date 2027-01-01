import { useState } from 'react';

/**
 * Tells a request from the refreshes that follow it. TanStack Query keeps a mutation pending until
 * the refreshes its `onSuccess` awaits have ended, so `isPending` alone says "still saving" after the
 * server has accepted the save.
 *
 * Pass `newRun` as `onMutate`. In `onSuccess`, call `enter(run)` with its third argument in the same
 * step that records the saved values, before awaiting any refresh. A phase belongs to one run: a later
 * run of the mutation is a request again, also while refreshes of an earlier one continue.
 */
export function useRefreshPhase() {
  const [refreshingRun, setRefreshingRun] = useState<object>();
  return {
    newRun: () => ({}),
    enter: (run: object) => setRefreshingRun(run),
    isActive: (mutation: { isPending: boolean; context: unknown }) =>
      mutation.isPending && refreshingRun !== undefined && mutation.context === refreshingRun,
  };
}
