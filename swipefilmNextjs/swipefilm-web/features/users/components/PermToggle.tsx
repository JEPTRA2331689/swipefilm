"use client";

import { useId } from "react";
import { cn } from "@/lib/utils";

export function PermToggle({
  label,
  description,
  checked,
  onChange,
  disabled,
}: {
  label: string;
  description: string;
  checked: boolean;
  onChange: () => void;
  disabled?: boolean;
}) {
  const id = useId();
  return (
    <div className="border-border group flex items-center justify-between gap-4 border-b py-3 last:border-0">
      <div>
        <label
          htmlFor={id}
          className="text-text-primary group-hover:text-accent cursor-pointer text-sm font-medium transition-colors"
        >
          {label}
        </label>
        <p id={`${id}-desc`} className="text-text-secondary mt-0.5 text-xs">
          {description}
        </p>
      </div>
      <button
        id={id}
        type="button"
        role="switch"
        aria-checked={checked}
        aria-describedby={`${id}-desc`}
        disabled={disabled}
        onClick={onChange}
        className={cn(
          "focus-visible:ring-accent relative h-6 w-10 flex-shrink-0 cursor-pointer transition-colors after:absolute after:-inset-x-0.5 after:-inset-y-2.5 after:content-[''] focus-visible:ring-2 focus-visible:outline-none disabled:cursor-not-allowed disabled:opacity-50",
          checked ? "bg-accent" : "bg-surface-alt border-border border",
        )}
      >
        <span
          className={cn(
            "absolute top-1 left-0 h-4 w-4 bg-white shadow transition-transform",
            checked ? "translate-x-5" : "translate-x-1",
          )}
        />
      </button>
    </div>
  );
}
