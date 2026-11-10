import { useEffect, useRef, useState, useSyncExternalStore } from 'react';
import type { InterviewAgendaEntry } from './interview-workspace';

type WorkspacePreferences = {
  selectedKey: string;
  scrollPositions: Record<string, number>;
};

const wideQuery = '(min-width: 1280px)';
function subscribeToWidth(listener: () => void) {
  const query = window.matchMedia(wideQuery);
  query.addEventListener('change', listener);
  return () => query.removeEventListener('change', listener);
}
const isWide = () => window.matchMedia(wideQuery).matches;

function readPreferences(key: string, entries: InterviewAgendaEntry[]): WorkspacePreferences {
  const defaults = {
    selectedKey: entries[0]?.key ?? '',
    scrollPositions: {},
  };
  try {
    const value: unknown = JSON.parse(localStorage.getItem(key) ?? 'null');
    if (!value || typeof value !== 'object') return defaults;
    const saved = value as Partial<WorkspacePreferences>;
    return {
      selectedKey: entries.some((entry) => entry.key === saved.selectedKey)
        ? saved.selectedKey!
        : defaults.selectedKey,
      scrollPositions: Object.fromEntries(
        entries.flatMap((entry) => {
          const position = saved.scrollPositions?.[entry.key];
          return typeof position === 'number' && Number.isFinite(position) && position >= 0
            ? [[entry.key, position]]
            : [];
        }),
      ),
    };
  } catch {
    return defaults;
  }
}

export function useInterviewWorkspace(storageKey: string, entries: InterviewAgendaEntry[]) {
  const wide = useSyncExternalStore(subscribeToWidth, isWide, () => false);
  const [preferences, setPreferences] = useState(() => readPreferences(storageKey, entries));
  const [agendaOpen, setAgendaOpen] = useState(false);
  const [referenceOpen, setReferenceOpen] = useState(false);
  const current = entries.find((entry) => entry.key === preferences.selectedKey) ?? entries[0];
  const scrollPositions = useRef({ ...preferences.scrollPositions });

  useEffect(() => {
    const persist = () => {
      try {
        // Navigation only. Private notes and candidate context never enter browser preferences.
        localStorage.setItem(
          storageKey,
          JSON.stringify({ ...preferences, scrollPositions: scrollPositions.current }),
        );
      } catch {
        // Storage may be unavailable; the workspace and server-backed notes still work.
      }
    };
    persist();
    window.addEventListener('pagehide', persist);
    return () => {
      persist();
      window.removeEventListener('pagehide', persist);
    };
  }, [preferences, storageKey]);

  return {
    wide,
    current,
    scrollPositions,
    rememberScroll: (key: string, top: number) => {
      scrollPositions.current[key] = top;
    },
    agendaOpen,
    referenceOpen,
    setAgendaOpen,
    setReferenceOpen,
    select: (entry: InterviewAgendaEntry) => {
      setPreferences((value) => ({ ...value, selectedKey: entry.key }));
      setAgendaOpen(false);
    },
  };
}
