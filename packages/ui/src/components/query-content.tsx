import { RefreshCwIcon } from 'lucide-react';
import { useState, type ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from './button';
import { ErrorMessage } from './error-message';
import { Skeleton } from './skeleton';
import { Spinner } from './spinner';

export function QueryContent<T>({
  state,
  loading,
  children,
}: {
  state: {
    data: T | undefined;
    error: Error | null;
    isPending: boolean;
    refetch: () => Promise<unknown>;
  };
  loading: string;
  children: (data: T) => ReactNode;
}) {
  const { t } = useTranslation('common');
  const status = state.error && 'status' in state.error ? state.error.status : undefined;
  // Retain mounted drafts through network/server failures, but hide snapshots after a refused read.
  const refused =
    typeof status === 'number' && status >= 400 && status < 500 && status !== 408 && status !== 429;
  const [rejected, setRejected] = useState(false);
  if (refused && !rejected) setRejected(true);
  else if (!state.error && state.data !== undefined && rejected) setRejected(false);
  // Retried failures retain Query's old data. Only a successful read may revive a refused snapshot.
  // A new query without data stays hidden until it succeeds; cached successful queries can render.
  const visible = !refused && !rejected;
  return (
    <>
      {state.error && (
        <div>
          <ErrorMessage error={state.error} />
          <Button variant="outline" onClick={() => void state.refetch()}>
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $['feedback.retry'])}
          </Button>
        </div>
      )}
      {visible && state.data !== undefined ? children(state.data) : null}
      {!state.error && (state.isPending || state.data === undefined) && (
        <div role="status" className="space-y-4 py-4">
          <span className="flex items-center gap-2 text-sm text-muted-foreground">
            <Spinner />
            {loading}
          </span>
          <Skeleton className="h-5 w-2/3" />
          <Skeleton className="h-24 w-full" />
        </div>
      )}
    </>
  );
}
