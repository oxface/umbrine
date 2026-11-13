import { themeInitializationScript } from '@umbrine/ui/lib/theme';
import { defineConfig } from 'vite';
import { tanstackRouter } from '@tanstack/router-plugin/vite';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import babel from '@rolldown/plugin-babel';
import tailwindcss from '@tailwindcss/vite';
import { fileURLToPath } from 'node:url';

export default defineConfig(() => {
  // Server-only environment: the browser always uses its own origin.
  const target = process.env.API_HTTPS;
  const proxy = target
    ? Object.fromEntries(
        ['/api', '/auth', '/signin-oidc', '/signout-callback-oidc', '/signout-oidc'].map((path) => [
          path,
          {
            target,
            // Preserve the public frontend host for OIDC redirect/callback URI construction.
            changeOrigin: false,
            // Local .NET development certificate; this proxy is used only by the Vite dev server.
            secure: false,
          },
        ]),
      )
    : undefined;
  return {
    plugins: [
      {
        name: 'umbrine-appearance',
        transformIndexHtml: () => [
          { tag: 'script', children: themeInitializationScript, injectTo: 'head-prepend' as const },
        ],
      },
      tanstackRouter({ target: 'react', autoCodeSplitting: true }),
      react(),
      babel({ presets: [reactCompilerPreset({ target: '19' })] }),
      tailwindcss(),
    ],
    resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
    // Include lazy routes so first visits do not trigger dependency reloads mid-edit.
    optimizeDeps: { entries: ['index.html', 'src/**/*.{ts,tsx}'] },
    server: { proxy },
  };
});
