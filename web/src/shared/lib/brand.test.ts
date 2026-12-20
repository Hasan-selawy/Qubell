// @vitest-environment jsdom
import { describe, expect, it } from "vitest";
import { applyBrandVars, BRAND_CSS_KEYS, brandAppearance, brandVariables, inkFor } from "./brand";

describe("brand helpers", () => {
  it("picks accessible black/white ink for brand backgrounds", () => {
    expect(inkFor("#f7e21a")).toBe("#000000");
    expect(inkFor("#a63d27")).toBe("#ffffff");
    expect(inkFor("#e3263e")).toBe("#000000");
    expect(inkFor("#14bba6")).toBe("#000000");
    expect(inkFor("#3053b5")).toBe("#ffffff");
  });

  it("produces consistent primary and secondary CSS variables and contrast tokens", () => {
    const vars = brandVariables("#a63d27", "#f7e21a");
    expect(vars).toEqual({
      "--accent": "#a63d27",
      "--accent-ink": "#ffffff",
      "--restaurant-secondary": "#f7e21a",
      "--restaurant-secondary-ink": "#000000",
      "--secondary": "#f7e21a",
      "--on-secondary": "#000000",
      "--brand": "#a63d27",
      "--on-brand": "#ffffff",
      "--ready-bg": "#a63d27",
      "--ready-fg": "#ffffff",
    });

    const appearance = brandAppearance("#a63d27", "#f7e21a");
    expect(appearance.branded).toBe(true);
    expect(appearance.twoTone).toBe(true);
    expect(appearance.css).toContain(':root,:root[data-theme="light"],:root[data-theme="dark"]{');
  });

  it("applies brand variables directly to documentElement and clears them without leaking", () => {
    const vars = brandVariables("#a63d27", "#f7e21a");
    applyBrandVars(vars);
    expect(document.documentElement.style.getPropertyValue("--brand")).toBe("#a63d27");
    expect(document.documentElement.style.getPropertyValue("--on-brand")).toBe("#ffffff");
    expect(document.documentElement.style.getPropertyValue("--secondary")).toBe("#f7e21a");
    expect(document.documentElement.style.getPropertyValue("--on-secondary")).toBe("#000000");

    applyBrandVars(null);
    for (const key of BRAND_CSS_KEYS) {
      expect(document.documentElement.style.getPropertyValue(key)).toBe("");
    }
  });
});
