import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import { VitePWA } from "vite-plugin-pwa";
import tailwindcss from "@tailwindcss/vite";
import { tanstackRouter } from "@tanstack/router-plugin/vite";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";

// Local HTTPS for `vite` and `vite preview`, using the .NET development certificate that the
// API also uses (see api/README.md). Falls back to HTTP when the files are missing, e.g. on
// Coolify builds or for anyone who has not exported the certificate.
const certDir = path.join(os.homedir(), ".aspnet", "https");
const certFile = path.join(certDir, "localhost.pem");
const keyFile = path.join(certDir, "localhost.key");
const https =
  fs.existsSync(certFile) && fs.existsSync(keyFile)
    ? { cert: fs.readFileSync(certFile), key: fs.readFileSync(keyFile) }
    : undefined;

// The API runs on its own port locally (see api/README.md). With VITE_API_URL unset, the app calls
// `/api` on its own origin and this proxy forwards it, so no CORS setup is needed locally.
const proxy = { "/api": "http://localhost:5252" };

// https://vite.dev/config/
export default defineConfig({
  server: { https, proxy },
  preview: { https, proxy },
  plugins: [
    VitePWA({
      registerType: "autoUpdate",
      // Precache the tab icons (both active and inactive) so they work offline.
      includeAssets: [
        "favicon.svg",
        "favicon-inactive.svg",
        "icons/apple-touch-icon.png",
      ],
      workbox: {
        clientsClaim: true,
        skipWaiting: true,
        cleanupOutdatedCaches: true,
        // Notification tap handler (public/notification-click.js), so a
        // "Rest over" notification brings the app back to the front.
        importScripts: ["notification-click.js"],
        // App files are already precached by hash. Only cache the external
        // exercise images at runtime; a catch-all rule here would also cache
        // index.html and old hashed chunks in a cache that is never cleaned up.
        runtimeCaching: [
          {
            urlPattern: ({ url }) =>
              url.origin === "https://raw.githubusercontent.com",
            handler: "CacheFirst",
            options: {
              cacheName: "exercise-images",
              expiration: { maxEntries: 500 },
              cacheableResponse: { statuses: [0, 200] },
            },
          },
        ],
      },
      manifest: {
        name: "Workout Tracker",
        short_name: "woTracker",
        description: "Simple workout tracking app",
        theme_color: "#242424",
        background_color: "#242424",
        display: "standalone",
        // Stable app identity. Must stay "/" (the id installed copies already
        // have); never change it, or browsers treat the app as a new install.
        id: "/",
        start_url: "/",
        icons: [
          {
            src: "icons/pwa-192x192-v2.png",
            sizes: "192x192",
            type: "image/png",
          },
          {
            src: "icons/pwa-512x512-v2.png",
            sizes: "512x512",
            type: "image/png",
            purpose: "any maskable",
          },
        ],
      },
    }),
    tanstackRouter({
      target: "react",
      // Each route's component is its own chunk, loaded when first visited,
      // so the home page doesn't download the session page or template forms.
      // The service worker precaches all chunks, so this stays offline-safe.
      autoCodeSplitting: true,
    }),
    tailwindcss(),
    react({
      babel: {
        plugins: [["babel-plugin-react-compiler"]],
      },
    }),
  ],
});
