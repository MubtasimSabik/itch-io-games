/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Game server URL for production builds, e.g. wss://flood-server.example.com */
  readonly VITE_SERVER_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
