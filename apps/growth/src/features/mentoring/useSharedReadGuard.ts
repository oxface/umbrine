import { useCallback, useEffect, useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';

// Losing one protected read ends this mounted shared workspace. Remove its other cached content
// after the view unmounts its children; retry must obtain a fresh authorized workspace first.
export function useSharedReadGuard(
  userId: string,
  organizationSlug: string,
  personSlug: string,
  prefix: 'growth-shared' | 'growth-review' = 'growth-shared',
) {
  const client = useQueryClient();
  const scope = `${prefix}:${userId}:${organizationSlug}:${personSlug}`;
  const [lostScope, setLostScope] = useState<string | null>(null);
  const revoke = useCallback(() => setLostScope(scope), [scope]);
  const lost = lostScope === scope;
  useEffect(
    () =>
      client.getQueryCache().subscribe((event) => {
        const key = event.query.queryKey;
        if (
          key[0] !== prefix ||
          key[1] !== userId ||
          key[2] !== organizationSlug ||
          key[3] !== personSlug
        )
          return;
        const error = event.query.state.error;
        const status = error && 'status' in error ? error.status : undefined;
        if (
          status === 401 ||
          status === 403 ||
          (status === 404 && (key[4] === 'workspace' || key[4] === 'roadmaps'))
        )
          setLostScope(scope);
        else if (status === 404)
          void client.invalidateQueries({
            queryKey: [prefix, userId, organizationSlug, personSlug, 'workspace'],
          });
      }),
    [client, userId, organizationSlug, personSlug, scope, prefix],
  );
  useEffect(() => {
    if (!lost) return;
    const queryKey = [prefix, userId, organizationSlug, personSlug];
    void client.cancelQueries({ queryKey }).then(() => client.removeQueries({ queryKey }));
    if (prefix === 'growth-review')
      void client.resetQueries({ queryKey: ['growth-review-work', userId, organizationSlug] });
  }, [client, userId, organizationSlug, personSlug, lost, prefix]);
  return { lost, revoke, retry: () => setLostScope(null) };
}
