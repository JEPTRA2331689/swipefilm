"use client";

import { useState, type InputHTMLAttributes } from "react";
import { Eye, EyeOff } from "lucide-react";
import { cn } from "@/lib/utils";

/** Champ mot de passe avec bouton pour l'afficher en clair. */
export function PasswordInput({
  className,
  ...props
}: Omit<InputHTMLAttributes<HTMLInputElement>, "type">) {
  const [visible, setVisible] = useState(false);
  const label = visible
    ? "Masquer le mot de passe"
    : "Afficher le mot de passe";
  const Icon = visible ? EyeOff : Eye;

  return (
    <div className="relative">
      <input
        {...props}
        type={visible ? "text" : "password"}
        autoCapitalize="none"
        spellCheck={false}
        className={cn(className, "pr-11")}
      />
      <button
        type="button"
        onClick={() => setVisible((v) => !v)}
        aria-label={label}
        title={label}
        className="text-text-secondary hover:text-text-primary focus-visible:ring-accent absolute inset-y-0 right-0 flex w-11 cursor-pointer items-center justify-center focus-visible:ring-2 focus-visible:outline-none focus-visible:ring-inset"
      >
        <Icon className="size-4" aria-hidden />
      </button>
    </div>
  );
}
