import { z } from "zod";

const hexColor = z.string().regex(/^#[a-fA-F0-9]{6}$/, "color");

export const brandingSchema = z.object({
  primaryColor: hexColor,
  secondaryColor: z.union([hexColor, z.literal("")]),
  defaultLanguage: z.enum(["Ar", "En"]),
});
export type BrandingValues = z.infer<typeof brandingSchema>;

const optionalLink = z
  .string()
  .trim()
  .max(2048, "reviewUrl")
  .refine((value) => {
    if (value === "") return true;
    try {
      const url = new URL(value);
      return url.protocol === "https:" && !url.username && !url.password && !value.includes("\\");
    } catch {
      return false;
    }
  }, "reviewUrl");
export const reviewUrlSchema = z.object({
  reviewUrl: optionalLink,
  socialUrl: optionalLink,
});
export type ReviewUrlValues = z.infer<typeof reviewUrlSchema>;

export const MAX_LOGO_BYTES = 2097152;
