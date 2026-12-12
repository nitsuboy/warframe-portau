import { fileURLToPath, URL } from 'node:url';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

const fromWeb = (path: string) => fileURLToPath(new URL(path, import.meta.url));

// Relative base so the build runs from any path, including static hosts.
export default defineConfig({
  base: './',
  plugins: [react()],
  resolve: {
    alias: {
      // Source-folder split: the kit is the GameKit submodule checked out next
      // to web/, the game is local.
      '@kit': fromWeb('../gamekit/web/src/kit'),
      '@game': fromWeb('./src/games/portau'),
      // The kit lives outside this package, so pin its bare imports to the
      // app's single copy instead of letting resolution climb out of web/.
      react: fromWeb('./node_modules/react'),
      'react-dom': fromWeb('./node_modules/react-dom'),
      '@microsoft/signalr': fromWeb('./node_modules/@microsoft/signalr'),
    },
    dedupe: ['react', 'react-dom'],
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/hub': {
        target: 'http://127.0.0.1:5000',
        ws: true,
      },
    },
    fs: {
      allow: ['..'],
    },
  },
});
