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
  // A failed refetch must not reveal an earlier authorized snapshot.
  if (state.error)
    return (
      <div>
        <ErrorMessage error={state.error} />
        <Button variant="outline" onClick={() => void state.refetch()}>
          {t(($) => $['feedback.retry'])}
        </Button>
      </div>
    );
  if (state.isPending || state.data === undefined) return <p role="status">{loading}</p>;
  return children(state.data);
}
