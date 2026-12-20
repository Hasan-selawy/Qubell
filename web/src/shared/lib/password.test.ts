import { describe, expect, it } from "vitest";
import { generatePassword } from "./password";
import { passwordSchema } from "./schemas";

describe("restaurant passwords", () => {
  it("requires eight characters and all four character classes", () => {
    expect(passwordSchema.safeParse("Eight9!x").success).toBe(true);
    expect(passwordSchema.safeParse("Eight9!").success).toBe(false);
    expect(passwordSchema.safeParse("Eight999").success).toBe(false);
  });

  it("generates a shorter password that passes validation", () => {
    const generated = generatePassword();
    expect(generated).toHaveLength(12);
    expect(passwordSchema.safeParse(generated).success).toBe(true);
  });
});
