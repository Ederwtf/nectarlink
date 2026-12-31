// Tailwind preset over tokens.css, which has to be loaded too: it has the light and dark values.
/** @type {import('tailwindcss').Config} */
module.exports = {
  theme: {
    extend: {
      colors: {
        accent: { DEFAULT: "var(--accent)", content: "var(--on-accent)" },
        background: "var(--background)",
        surface: { DEFAULT: "var(--surface)", elevated: "var(--surface-elevated)" },
        fill: { DEFAULT: "var(--fill)", strong: "var(--fill-strong)" },
        label: { DEFAULT: "var(--label)", secondary: "var(--label-secondary)", tertiary: "var(--label-tertiary)" },
        separator: "var(--separator)",
        destructive: "var(--destructive)",
      },
      fontFamily: { sans: ["var(--font)"] },
      fontSize: {
        "large-title": ["2.125rem", { lineHeight: "2.5625rem", letterSpacing: "-0.02em", fontWeight: "700" }],
        "title-1": ["1.75rem", { lineHeight: "2.125rem", letterSpacing: "-0.02em", fontWeight: "700" }],
        "title-2": ["1.375rem", { lineHeight: "1.75rem", letterSpacing: "-0.015em", fontWeight: "700" }],
        "title-3": ["1.25rem", { lineHeight: "1.5625rem", letterSpacing: "-0.01em", fontWeight: "600" }],
        headline: ["1.0625rem", { lineHeight: "1.375rem", fontWeight: "600" }],
        body: ["1.0625rem", { lineHeight: "1.375rem" }],
        callout: ["1rem", { lineHeight: "1.3125rem" }],
        subhead: ["0.9375rem", { lineHeight: "1.25rem" }],
        footnote: ["0.8125rem", { lineHeight: "1.125rem" }],
        "caption-1": ["0.75rem", { lineHeight: "1rem", letterSpacing: "0.01em" }],
        "caption-2": ["0.6875rem", { lineHeight: "0.8125rem", letterSpacing: "0.02em" }],
      },
      borderRadius: {
        control: "var(--radius-control)",
        card: "var(--radius-card)",
        sheet: "var(--radius-sheet)",
      },
      transitionTimingFunction: { spring: "var(--spring)" },
      transitionDuration: { spring: "420ms", leave: "150ms" },
    },
  },
};
