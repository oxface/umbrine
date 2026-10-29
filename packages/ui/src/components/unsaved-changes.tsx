import {
  createContext,
  useCallback,
  useContext,
  useId,
  useLayoutEffect,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { UnsavedChangesDialog } from './unsaved-changes-dialog';

interface UnsavedChangesContextValue {
  blocked: boolean;
  register: (id: string, enabled: boolean) => void;
  confirm: () => Promise<boolean>;
}
const UnsavedChangesContext = createContext<UnsavedChangesContextValue | null>(null);

export function UnsavedChangesProvider({ children }: { children: ReactNode }) {
  const registrations = useRef(new Set<string>());
  const [blocked, setBlocked] = useState(false);
  const [open, setOpen] = useState(false);
  const pending = useRef<((proceed: boolean) => void) | null>(null);
  const register = useCallback((id: string, enabled: boolean) => {
    if (enabled) registrations.current.add(id);
    else registrations.current.delete(id);
    setBlocked(registrations.current.size > 0);
  }, []);
  const confirm = useCallback(() => {
    // Read live registrations: a successful save can clear its form during layout cleanup,
    // immediately before an accepted canonical-address navigation in a passive effect.
    if (registrations.current.size === 0) return Promise.resolve(true);
    if (pending.current) return Promise.resolve(false);
    setOpen(true);
    return new Promise<boolean>((resolve) => {
      pending.current = resolve;
    });
  }, []);
  const decide = (proceed: boolean) => {
    const resolve = pending.current;
    pending.current = null;
    setOpen(false);
    resolve?.(proceed);
  };
  return (
    <UnsavedChangesContext value={{ blocked, register, confirm }}>
      {children}
      <UnsavedChangesDialog open={open} onStay={() => decide(false)} onLeave={() => decide(true)} />
    </UnsavedChangesContext>
  );
}

export function useHasUnsavedChanges() {
  return useContext(UnsavedChangesContext)?.blocked ?? false;
}

export function useUnsavedChangesController() {
  const context = useContext(UnsavedChangesContext);
  if (!context) throw new Error('UnsavedChangesProvider is required.');
  return context;
}

export function useUnsavedChanges(enabled: boolean) {
  const id = useId();
  const { register } = useUnsavedChangesController();
  useLayoutEffect(() => {
    register(id, enabled);
    return () => register(id, false);
  }, [register, id, enabled]);
}
