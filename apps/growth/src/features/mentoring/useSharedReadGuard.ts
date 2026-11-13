import { useCallback, useEffect, useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';

// Losing one protected read ends this mounted shared workspace. Remove its other cached content
// after the view unmounts its children; retry must obtain a fresh authorized workspace first.
export function useSharedReadGuard(userId: string, organizationSlug: string, personSlug: string) {
  const client = useQueryClient();
  const scope = `${userId}:${organizationSlug}:${personSlug}`;
  const [lostScope, setLostScope] = useState<string | null>(null);
  const revoke = useCallback(() => setLostScope(scope), [scope]);
  const lost = lostScope === scope;
  useEffect(
    () =>
      client.getQueryCache().subscribe((event) => {
        const key = event.query.queryKey;
        if (
          key[0] !== 'growth-shared' ||
          key[1] !== userId ||
          key[2] !== organizationSlug ||
          key[3] !== personSlug
        )
          return;
        const error = event.query.state.error;
        const status = error && 'status' in error ? error.status : undefined;
        if (status === 401 || status === 403 || (status === 404 && key[4] === 'workspace'))
          setLostScope(scope);
        else if (status === 404)
          void client.invalidateQueries({
            queryKey: ['growth-shared', userId, organizationSlug, personSlug, 'workspace'],
          });
      }),
    [client, userId, organizationSlug, personSlug, scope],
  );
  useEffect(() => {
    if (!lost) return;
    const queryKey = ['growth-shared', userId, organizationSlug, personSlug];
    void client.cancelQueries({ queryKey }).then(() => client.removeQueries({ queryKey }));
  }, [client, userId, organizationSlug, personSlug, lost]);
  return { lost, revoke, retry: () => setLostScope(null) };
}
