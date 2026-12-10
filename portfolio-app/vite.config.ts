import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// Local backends this app talks to. Proxied in dev so the browser
// never has to make cross-origin requests to raw IPs.
export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: { "@": "/src" },
  },
  server: {
    port: 5175,
    proxy: {
      "/api": {
        target: "http://10.42.0.242:8200",
        changeOrigin: true,
      },
      "/jobs": {
        target: "http://10.42.0.243:8100",
        changeOrigin: true,
      },
      "/tts": {
        target: "http://10.42.0.243:5000",
        changeOrigin: true,
      },
    },
  },
});
