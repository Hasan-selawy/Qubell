import query from "@tanstack/eslint-plugin-query";
import nextVitals from "eslint-config-next/core-web-vitals";
import nextTypescript from "eslint-config-next/typescript";

const config = [
  { ignores: [".next/**", "playwright-report/**", "test-results/**", "src/shared/api/schema.d.ts", "public/sw.js"] },
  ...nextVitals,
  ...nextTypescript,
  ...query.configs["flat/recommended"],
  {
    rules: {
      "@typescript-eslint/no-explicit-any": "error",
      "@typescript-eslint/no-non-null-assertion": "off",
    },
  },
];

export default config;
