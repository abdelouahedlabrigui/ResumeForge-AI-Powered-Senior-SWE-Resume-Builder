/** @type {import('tailwindcss').Config} */
export default {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        paper: "#FAF8F3",
        ink: "#14201F",
        pine: "#0F2A2E",
        pine2: "#173B3F",
        brass: "#C98A3E",
        brass2: "#A9702D",
        moss: "#4C7A63",
        slate: "#5B6470",
        line: "#DDD6C6",
      },
      fontFamily: {
        display: ["'Fraunces'", "serif"],
        body: ["'IBM Plex Sans'", "sans-serif"],
        mono: ["'IBM Plex Mono'", "monospace"],
      },
      maxWidth: {
        feed: "680px",
      },
    },
  },
  plugins: [],
};
