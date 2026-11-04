import type { FieldValues, Path, UseFormSetError } from "react-hook-form";
import { ApiError } from "@/shared/api/errors";

/** Puts API field errors on the form. Returns false when none matched a known field. */
export function applyFieldErrors<T extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<T>,
  known: readonly Path<T>[],
): boolean {
  if (!(error instanceof ApiError) || !error.fields) return false;
  let matched = false;
  for (const [field, messages] of Object.entries(error.fields)) {
    const name = known.find((candidate) => candidate.toLowerCase() === field.toLowerCase());
    if (name) {
      setError(name, { type: "server", message: messages[0] ?? "" });
      matched = true;
    }
  }
  return matched;
}
