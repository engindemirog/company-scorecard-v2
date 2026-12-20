import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

// Determinism (docs/testing.md): sabit saat dilimi ve dil; tek seferlik koşu, izleme yok.
process.env.TZ = 'Europe/Istanbul';

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: { '/api': 'http://localhost:5080' },
  },
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: ['./src/test/setup.ts'],
    pool: 'forks',
    watch: false,
    env: { VITE_DISABLE_MOTION: '1' },
  },
});
