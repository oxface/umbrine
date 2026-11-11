import type { ReactNode } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from './button';
import { ErrorMessage } from './error-message';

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
  return (
    <>
      {state.error && (
        <div>
          <ErrorMessage error={state.error} />
          <Button variant="outline" onClick={() => void state.refetch()}>
            {t(($) => $['feedback.retry'])}
          </Button>
        </div>
      )}
      {!refused && state.data !== undefined ? children(state.data) : null}
      {!state.error && (state.isPending || state.data === undefined) && (
        <p role="status">{loading}</p>
      )}
    </>
  );
}
