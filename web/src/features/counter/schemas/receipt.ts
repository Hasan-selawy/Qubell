import { z } from "zod";

export const receiptSchema = z.object({
  number: z
    .string()
    .trim()
    .regex(/^[0-9]{1,9}$/, "receipt")
    .refine((value) => Number(value) > 0, "receipt"),
});
export type ReceiptValues = z.infer<typeof receiptSchema>;
