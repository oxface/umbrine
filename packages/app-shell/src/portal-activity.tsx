import { useSyncExternalStore } from 'react';
import { useIsFetching, useIsMutating } from '@tanstack/react-query';
import { useRouterState } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { useHasUnsavedChanges } from '@umbrine/ui/components/unsaved-changes';
import { CheckIcon, LoaderCircleIcon, PencilLineIcon } from 'lucide-react';

let snapshot = { jobs: 0, saved: false, message: '' };
const listeners = new Set<() => void>();
let expiry: ReturnType<typeof setTimeout> | undefined;
const subscribe = (listener: () => void) => {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
};
const current = () => snapshot;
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

// TanStack mutations are observed automatically. Use this hook for other async operations.
export function usePortalActivity() {
  return {
    run: async <T,>(operation: () => Promise<T>, successMessage?: string): Promise<T> => {
      clearPortalSaved();
      update({ ...snapshot, jobs: snapshot.jobs + 1 });
      try {
        const result = await operation();
        reportPortalSaved(successMessage);
        return result;
      } finally {
        update({ ...snapshot, jobs: snapshot.jobs - 1 });
      }
    },
  };
}

export function PortalActivityIndicator() {
  const { t } = useTranslation('common');
  const activity = useSyncExternalStore(subscribe, current, current);
  const saving = useIsMutating({ predicate: (mutation) => mutation.meta?.activity !== 'work' });
  const working = useIsMutating({ predicate: (mutation) => mutation.meta?.activity === 'work' });
  // Background refreshes keep their existing content and should not announce page loading.
  const fetching = useIsFetching({ predicate: (query) => query.state.data === undefined });
  const unsaved = useHasUnsavedChanges();
  const navigating = useRouterState({
    select: (state) => state.isLoading || state.status === 'pending',
  });
  const busy = navigating || saving + working + activity.jobs > 0 || (!unsaved && fetching > 0);
  const state = navigating
    ? 'loading'
    : saving
      ? 'saving'
      : working || activity.jobs
        ? 'working'
        : unsaved
          ? 'unsaved'
          : fetching
            ? 'loading'
            : activity.saved
              ? 'saved'
              : 'idle';
  const label =
    state === 'saving'
      ? t(($) => $['activity.saving'])
      : state === 'working'
        ? t(($) => $['activity.working'])
        : state === 'unsaved'
          ? t(($) => $['activity.unsaved'])
          : state === 'loading'
            ? t(($) => $['activity.loading'])
            : activity.message || t(($) => $['activity.saved']);

  return (
    <div
      role="status"
      aria-label={t(($) => $['activity.title'])}
      data-state={state}
      className={`fixed bottom-4 left-4 z-40 flex min-h-9 items-center gap-2 rounded-lg border border-border bg-card px-3 py-2 text-xs text-muted-foreground shadow-sm sm:static sm:min-w-28 sm:justify-end sm:border-0 sm:bg-transparent sm:p-0 sm:shadow-none ${state === 'idle' ? 'invisible' : ''}`}
    >
      {state !== 'idle' && (
        <>
          {busy ? (
            <LoaderCircleIcon
              aria-hidden="true"
              className="size-4 animate-spin motion-reduce:animate-none"
            />
          ) : unsaved ? (
            <PencilLineIcon aria-hidden="true" className="size-4" />
          ) : (
            <CheckIcon aria-hidden="true" className="size-4 text-primary" />
          )}
          <span>{label}</span>
        </>
      )}
    </div>
  );
}
