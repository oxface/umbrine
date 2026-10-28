import { useEffect, useState, type Dispatch, type SetStateAction } from 'react';

// The caller owns the schema and must remount its workspace when the scope key changes.
// Store view preferences only; records, authorization and in-progress edits stay elsewhere.
export function useLocalPreferences<T>(
  key: string,
  defaults: T,
  parse: (value: unknown) => T,
): [T, Dispatch<SetStateAction<T>>] {
  const [preferences, setPreferences] = useState<T>(() => {
    try {
      const saved = window.localStorage.getItem(key);
      return saved === null ? defaults : parse(JSON.parse(saved));
    } catch {
      return defaults;
    }
  });

  useEffect(() => {
    try {
      window.localStorage.setItem(key, JSON.stringify(preferences));
    } catch {
      // Disabled/full storage must not prevent working with the collection.
    }
  }, [key, preferences]);

  return [preferences, setPreferences];
}
