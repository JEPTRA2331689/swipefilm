import type { ButtonHTMLAttributes } from "react";
import { Button } from "@/components/ui/Button";
import { cn } from "@/lib/utils";

// Chip de filtre à choix unique (disponibilité, type de contenu, plateforme).
// Avant : Button secondary + mêmes surcharges recopiées dans chaque page.
// aria-pressed annonce l'état sélectionné ; la couleur n'est pas le seul
// indicateur (fond + bordure changent aussi).

const selectedTone = {
  accent: "border-accent bg-accent/15 text-accent",
  secondary: "border-secondary bg-secondary/10 text-secondary",
} as const;

export function FilterChip({
  selected,
  tone = "accent",
  size = "md",
  className,
  children,
  ...props
}: {
  selected: boolean;
  tone?: keyof typeof selectedTone;
  /** sm : barres de filtres denses (swipe). */
  size?: "sm" | "md";
} & ButtonHTMLAttributes<HTMLButtonElement>) {
  return (
    <Button
      variant="secondary"
      size="sm"
      aria-pressed={selected}
      className={cn(
        "rounded-pill whitespace-nowrap",
        size === "md" ? "text-label px-4 py-1.5" : "px-3 py-1 text-xs",
        selected && selectedTone[tone],
        className,
      )}
      {...props}
    >
      {children}
    </Button>
  );
}
