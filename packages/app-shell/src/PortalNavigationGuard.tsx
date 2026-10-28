import type { ReactNode } from 'react';
import { useBlocker } from '@tanstack/react-router';
import {
  UnsavedChangesProvider,
  useUnsavedChangesController,
} from '@umbrine/ui/components/unsaved-changes';

export function PortalNavigationGuard({ children }: { children: ReactNode }) {
  return (
    <UnsavedChangesProvider>
      <RouterNavigationGuard />
      {children}
    </UnsavedChangesProvider>
  );
}
function RouterNavigationGuard() {
  const { blocked, confirm } = useUnsavedChangesController();
  useBlocker({
    shouldBlockFn: async () => !(await confirm()),
    enableBeforeUnload: blocked,
  });
  return null;
}
