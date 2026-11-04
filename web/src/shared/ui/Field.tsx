import { useId, type InputHTMLAttributes, type ReactNode, type Ref } from "react";

export const inputClass =
  "min-h-tap w-full rounded-control border border-line-strong bg-surface px-4 py-2 text-strong placeholder:text-muted aria-invalid:border-danger";

interface FieldProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string;
  error?: string | undefined;
  hint?: ReactNode;
  ref?: Ref<HTMLInputElement>;
}

/** Label above, hint and error below. */
export function Field({ label, error, hint, id, ...input }: FieldProps) {
  const generated = useId();
  const inputId = id ?? generated;
  const descriptionId = `${inputId}-description`;
  return (
    <div className="flex min-w-0 flex-col gap-2">
      <label htmlFor={inputId} className="font-semibold text-strong">
        {label}
      </label>
      <input
        id={inputId}
        className={inputClass}
        aria-invalid={error ? true : undefined}
        aria-describedby={error || hint ? descriptionId : undefined}
        {...input}
      />
      {error || hint ? (
        <p id={descriptionId} className={`text-sm ${error ? "text-danger-text" : "text-muted"}`}>
          {error ?? hint}
        </p>
      ) : null}
    </div>
  );
}
