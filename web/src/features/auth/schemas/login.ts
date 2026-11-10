import { z } from "zod";

export const loginSchema = z.object({
  identifier: z.string().trim().min(1, "required").max(256, "required"),
  password: z.string().min(1, "required").max(1024, "required"),
});
export type LoginValues = z.infer<typeof loginSchema>;
