import type { ButtonHTMLAttributes } from "react";

type Variant = "primary" | "secondary" | "ghost" | "danger";

const variants: Record<Variant, string> = {
  // Solid opaque fills only — opacity/brightness hover shifts axe's sampled contrast.
  primary: "bg-brand text-on-brand border-transparent",
  secondary: "bg-surface text-strong border-line-strong hover:bg-surface-2",
  ghost: "bg-transparent text-brand-text border-transparent hover:bg-surface-2",
  danger: "bg-danger text-on-danger border-transparent",
};

export const buttonClass = (variant: Variant = "primary", className = "") =>
  `inline-flex min-h-tap items-center justify-center gap-2 rounded-control border-2 px-5 py-2 text-center font-semibold no-underline transition-transform active:scale-[0.98] disabled:cursor-not-allowed disabled:border-transparent disabled:bg-surface-2 disabled:text-muted ${variants[variant]} ${className}`;

export function Button({
  variant = "primary",
  className,
  type = "button",
  ...props
}: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: Variant }) {
  return <button type={type} className={buttonClass(variant, className)} {...props} />;
}
