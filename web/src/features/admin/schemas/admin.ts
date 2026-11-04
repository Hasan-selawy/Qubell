import { z } from "zod";
import { passwordSchema } from "@/shared/lib/schemas";

export const ownerSchema = z.object({
  login: z
    .string()
    .trim()
    .min(1, "required")
    .max(120, "login")
    .regex(/^[a-zA-Z0-9@._-]+$/, "login"),
  name: z.string().trim().min(1, "required").max(120, "required"),
  password: passwordSchema,
});
export type OwnerValues = z.infer<typeof ownerSchema>;

export const restaurantSchema = z.object({
  name: z.string().trim().min(1, "required").max(120, "required"),
  slug: z.string().regex(/^[a-z0-9][a-z0-9-]{1,38}[a-z0-9]$/, "slug"),
  ownerId: z.string().min(1, "required"),
  timeZone: z.string().trim().min(1, "required"),
});
export type RestaurantValues = z.infer<typeof restaurantSchema>;

export const restaurantEditSchema = restaurantSchema.pick({ name: true, timeZone: true });
export type RestaurantEditValues = z.infer<typeof restaurantEditSchema>;

export const branchSchema = z.object({
  restaurantId: z.string().min(1, "required"),
  name: z.string().trim().min(1, "required").max(120, "required"),
  login: z.string().regex(/^[a-zA-Z0-9_-]{1,64}$/, "login"),
  password: passwordSchema,
});
export type BranchValues = z.infer<typeof branchSchema>;
