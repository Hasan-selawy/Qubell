import { z } from "zod";

/** Mirrors PasswordValueValidator on the API. Messages are translation keys under `validation`. */
export const passwordSchema = z
  .string()
  .min(12, "password")
  .max(128, "password")
  .regex(/[a-z]/, "password")
  .regex(/[A-Z]/, "password")
  .regex(/[0-9]/, "password")
  .regex(/[^a-zA-Z0-9]/, "password");

export const passwordForm = z.object({ password: passwordSchema });
export type PasswordForm = z.infer<typeof passwordForm>;
