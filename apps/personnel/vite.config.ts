import { umbrineBuildInfo } from '../../eng/repository/build/build-info.ts';
import { portalStartup } from '@umbrine/app-shell/portal-startup';
import { defineConfig } from 'vite';
import { tanstackRouter } from '@tanstack/router-plugin/vite';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import babel from '@rolldown/plugin-babel';
import tailwindcss from '@tailwindcss/vite';
import { fileURLToPath } from 'node:url';

export default defineConfig(({ command, mode }) => {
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
          },
        ]),
      )
    : undefined;
  return {
    plugins: [
      umbrineBuildInfo(),
      portalStartup,
      tanstackRouter({ target: 'react', autoCodeSplitting: true }),
      react(),
      babel({ presets: [reactCompilerPreset({ target: '19' })] }),
      tailwindcss(),
      command === 'build' &&
        mode === 'e2e' && {
          name: 'e2e-localization-fixture',
          transformIndexHtml: {
            order: 'pre',
            handler: () => [
              {
                tag: 'script',
                attrs: { type: 'module', src: '/e2e-localization.ts' },
                injectTo: 'body',
              },
            ],
          },
        },
    ],
    resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
    // Include lazy routes so first visits do not trigger dependency reloads mid-edit.
    optimizeDeps: { entries: ['index.html', 'src/**/*.{ts,tsx}'] },
    server: { proxy },
  };
});
