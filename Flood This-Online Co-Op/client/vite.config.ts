import { defineConfig } from 'vite';

export default defineConfig({
  // Relative asset paths, so the build works from any folder. itch.io serves
  // HTML5 games from a sub-path, not the domain root.
  base: './',
  build: {
    // The game bundle is ~525 kB (~165 kB gzipped), almost all PixiJS and the
    // Colyseus SDK. That's fine for a game that loads once, so the warning
    // limit is raised instead of splitting it.
    chunkSizeWarningLimit: 700,
  },
  server: {
    // Listen on all network interfaces, so phones on the same Wi-Fi can open
    // the dev server at http://<your-local-ip>:5173.
    host: true,
    port: 5173,
  },
});
