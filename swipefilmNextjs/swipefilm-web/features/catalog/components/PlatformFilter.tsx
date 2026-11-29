"use client";

import Link from "next/link";
import { cn } from "@/lib/utils";
import { useStreamingProviders } from "../useStreamingProviders";

// Rangée de filtres plateformes : chacun mène à la page de la plateforme, qui
// reprend les sections de l'accueil limitées à son catalogue.
export function PlatformFilter({ activeId = null }: { activeId?: number | null }) {
  const providers = useStreamingProviders();
  if (providers.length === 0) return null;

  const chip = "rounded-pill border px-4 py-1.5 text-[13px] whitespace-nowrap transition-colors";
  const idle = "border-border bg-surface text-text-secondary hover:text-text-primary";
  const active = "border-accent bg-accent/15 text-accent";

  return (
    <nav aria-label="Plateformes de streaming" className="scrollbar-none flex gap-1.5 overflow-x-auto">
      <Link href="/home" className={cn(chip, activeId === null ? active : idle)}>
        Toutes plateformes
      </Link>
      {providers.map((p) => (
        <Link
          key={p.id}
          href={`/platform?id=${p.id}`}
          aria-current={activeId === p.id ? "page" : undefined}
          className={cn(chip, activeId === p.id ? active : idle)}
        >
          {p.name}
        </Link>
      ))}
    </nav>
  );
}
