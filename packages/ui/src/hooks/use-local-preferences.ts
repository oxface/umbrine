import { useCallback, useEffect, useState, type Dispatch, type SetStateAction } from 'react';

// Pass null until the preference scope is resolved. Schema validation belongs to the caller.
// Store view preferences only; records, authorization and in-progress edits stay elsewhere.
export function useLocalPreferences<T>(
  key: string | null,
  defaults: T,
  parse: (value: unknown) => T,
): [T, Dispatch<SetStateAction<T>>] {
  function read() {
    if (key === null) return defaults;
    try {
      const saved = window.localStorage.getItem(key);
      return saved === null ? defaults : parse(JSON.parse(saved));
    } catch {
      return defaults;
    }
  }

  const [state, setState] = useState(() => ({ key, preferences: read() }));
  let scoped = state;
  if (state.key !== key) {
    scoped = { key, preferences: read() };
    setState(scoped);
  }

  useEffect(() => {
    if (scoped.key === null) return;
    try {
      window.localStorage.setItem(scoped.key, JSON.stringify(scoped.preferences));
    } catch {
      // Disabled/full storage must not prevent working with the collection.
    }
  }, [scoped]);

  const setPreferences = useCallback<Dispatch<SetStateAction<T>>>(
    (update) =>
      setState((current) => {
        if (current.key !== key) return current;
        const preferences =
          typeof update === 'function'
            ? (update as (previous: T) => T)(current.preferences)
            : update;
        return Object.is(preferences, current.preferences) ? current : { key, preferences };
      }),
    [key],
  );

  return [scoped.preferences, setPreferences];
}
