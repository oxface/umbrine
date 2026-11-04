export type ThemeMode = 'light' | 'dark' | 'system';

// Self-contained so Vite can install the same function before the first paint in every portal.
export function initializeTheme() {
  const root = document.documentElement;
  let saved: string | undefined;
  try {
    saved = document.cookie
      .split('; ')
      .find((value) => value.startsWith('umbrine-theme='))
      ?.split('=')[1];
  } catch {
    /* Storage policy must not prevent rendering. */
  }
  if (!saved) {
    try {
      saved = localStorage.getItem('umbrine:theme') ?? undefined;
    } catch {
      /* Session-only preference. */
    }
  }
  const candidate = saved ?? root.dataset.themeMode;
  const mode = candidate === 'light' || candidate === 'dark' ? candidate : 'system';
  const dark =
    mode === 'dark' || (mode === 'system' && matchMedia('(prefers-color-scheme: dark)').matches);
  root.dataset.themeMode = mode;
  root.classList.toggle('dark', dark);
  root.style.colorScheme = dark ? 'dark' : 'light';
}

export const themeInitializationScript = `(${initializeTheme.toString()})();`;

export function setThemeMode(mode: ThemeMode) {
  try {
    document.cookie = `umbrine-theme=${mode}; Path=/; Max-Age=31536000; SameSite=Lax${location.protocol === 'https:' ? '; Secure' : ''}`;
  } catch {
    /* Session-only preference. */
  }
  try {
    localStorage.setItem('umbrine:theme', mode);
  } catch {
    /* Session-only preference. */
  }
  document.documentElement.dataset.themeMode = mode;
  document.documentElement.classList.toggle(
    'dark',
    mode === 'dark' || (mode === 'system' && matchMedia('(prefers-color-scheme: dark)').matches),
  );
  document.documentElement.style.colorScheme = document.documentElement.classList.contains('dark')
    ? 'dark'
    : 'light';
  window.dispatchEvent(new Event('umbrine:theme'));
}

export function getThemeMode(): ThemeMode {
  const mode = document.documentElement.dataset.themeMode;
  return mode === 'light' || mode === 'dark' ? mode : 'system';
}

export function subscribeTheme(onChange: () => void) {
  const media = matchMedia('(prefers-color-scheme: dark)');
  const synchronize = () => {
    initializeTheme();
    onChange();
  };
  const storage = (event: StorageEvent) => {
    if (event.key === 'umbrine:theme' || event.key === null) synchronize();
  };
  media.addEventListener('change', synchronize);
  window.addEventListener('focus', synchronize);
  window.addEventListener('storage', storage);
  window.addEventListener('umbrine:theme', onChange);
  return () => {
    media.removeEventListener('change', synchronize);
    window.removeEventListener('focus', synchronize);
    window.removeEventListener('storage', storage);
    window.removeEventListener('umbrine:theme', onChange);
  };
}
