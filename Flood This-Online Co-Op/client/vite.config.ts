import { defineConfig } from 'vite';

export default defineConfig({
  // Relative asset paths, so the build works from any folder. itch.io serves
  // HTML5 games from a sub-path, not the domain root.
  base: './',
  server: {
    // Listen on all network interfaces, so phones on the same Wi-Fi can open
    // the dev server at http://<your-local-ip>:5173.
    host: true,
    port: 5173,
  },
});
