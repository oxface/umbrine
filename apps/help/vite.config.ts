import { umbrineBuildInfo } from '../../eng/repository/build/build-info.ts';
import { themeInitializationScript } from '@umbrine/ui/lib/theme';
import { defineConfig } from 'vite';
import { tanstackRouter } from '@tanstack/router-plugin/vite';
import react, { reactCompilerPreset } from '@vitejs/plugin-react';
import babel from '@rolldown/plugin-babel';
import tailwindcss from '@tailwindcss/vite';
import { fileURLToPath } from 'node:url';

export default defineConfig({
  plugins: [
    umbrineBuildInfo(),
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
  optimizeDeps: { entries: ['index.html', 'src/**/*.{ts,tsx}'] },
});
