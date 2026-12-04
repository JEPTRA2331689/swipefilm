import type { ReactNode } from "react";
import type { LucideIcon } from "lucide-react";
import { AlertTriangle, Sparkles } from "lucide-react";
import { cn } from "@/lib/utils";
import { Button } from "@/components/ui/Button";

// États d'écran partagés (UI Stack) : vide, erreur, partiel, chargement.
// L'état « idéal » reste propre à chaque page.

/** État vide : explique pourquoi il n'y a rien et propose une issue. */
export function EmptyState({
  icon: Icon,
  title,
  description,
  action,
  className,
}: {
  icon: LucideIcon;
  title: string;
  description?: ReactNode;
  action?: ReactNode;
  className?: string;
}) {
  return (
    <div
      className={cn(
        "flex flex-col items-center justify-center gap-3 px-4 py-16 text-center",
        className,
      )}
    >
      <Icon className="text-text-muted size-10" aria-hidden />
      <h2 className="text-text-primary text-base font-semibold">{title}</h2>
      {description && (
        <p className="text-text-secondary max-w-sm text-sm">{description}</p>
      )}
      {action && (
        <div className="mt-2 flex flex-wrap justify-center gap-2">{action}</div>
      )}
    </div>
  );
}

/** État d'erreur : message compréhensible et « Réessayer » quand c'est possible. */
export function ErrorState({
  message,
  onRetry,
  action,
  className,
}: {
  message: string;
  onRetry?: () => void;
  action?: ReactNode;
  className?: string;
}) {
  return (
    <div
      role="alert"
      className={cn(
        "flex flex-col items-center justify-center gap-3 px-4 py-16 text-center",
        className,
      )}
    >
      <AlertTriangle className="text-error size-10" aria-hidden />
      <h2 className="text-text-primary text-base font-semibold">
        Chargement impossible
      </h2>
      <p className="text-text-secondary max-w-sm text-sm">{message}</p>
      <div className="mt-2 flex flex-wrap justify-center gap-2">
        {onRetry && (
          <Button variant="outline" size="sm" onClick={onRetry}>
            Réessayer
          </Button>
        )}
        {action}
      </div>
    </div>
  );
}

/** État partiel : du contenu existe, mais peu — on dit comment obtenir plus. */
export function PartialHint({
  children,
  action,
  className,
}: {
  children: ReactNode;
  action?: ReactNode;
  className?: string;
}) {
  return (
    <div
      className={cn(
        "border-accent/30 bg-accent/5 mx-4 my-6 flex flex-col items-start gap-3 border p-4 sm:flex-row sm:items-center md:mx-12",
        className,
      )}
    >
      <Sparkles className="text-accent size-5 flex-shrink-0" aria-hidden />
      <p className="text-text-secondary flex-1 text-sm">{children}</p>
      {action}
    </div>
  );
}

// ─── Chargement : squelettes à la forme du contenu attendu ──────────

const pulse = "bg-surface-alt animate-pulse";

export function PosterGridSkeleton({ count = 12 }: { count?: number }) {
  return (
    <div
      aria-busy="true"
      aria-label="Chargement"
      className="flex flex-wrap gap-4"
    >
      {Array.from({ length: count }).map((_, i) => (
        <div
          key={i}
          className={cn(
            pulse,
            "rounded-card aspect-[2/3] w-[140px] sm:w-[152px]",
          )}
        />
      ))}
    </div>
  );
}

export function ListRowsSkeleton({ count = 5 }: { count?: number }) {
  return (
    <div aria-busy="true" aria-label="Chargement" className="space-y-3">
      {Array.from({ length: count }).map((_, i) => (
        <div key={i} className="border-border flex gap-3 border p-3">
          <div className={cn(pulse, "aspect-[2/3] w-14 flex-shrink-0")} />
          <div className="flex flex-1 flex-col gap-2 py-1">
            <div className={cn(pulse, "h-4 w-2/3")} />
            <div className={cn(pulse, "h-3 w-1/3")} />
            <div className={cn(pulse, "mt-auto h-7 w-24")} />
          </div>
        </div>
      ))}
    </div>
  );
}

export function DetailSkeleton() {
  return (
    <div aria-busy="true" aria-label="Chargement">
      <div
        className={cn(pulse, "h-[52vw] max-h-[700px] min-h-[300px] w-full")}
      />
      <div className="-mt-24 flex flex-col gap-5 px-4 sm:flex-row sm:px-8 md:px-16 lg:px-24">
        <div
          className={cn(pulse, "aspect-[2/3] w-1/3 flex-shrink-0 sm:w-1/6")}
        />
        <div className="flex flex-1 flex-col gap-3 pt-3">
          <div className={cn(pulse, "h-10 w-2/3")} />
          <div className="flex gap-2">
            <div className={cn(pulse, "h-9 w-24")} />
            <div className={cn(pulse, "h-9 w-24")} />
          </div>
          <div className={cn(pulse, "mt-4 h-4 w-full")} />
          <div className={cn(pulse, "h-4 w-5/6")} />
          <div className={cn(pulse, "h-4 w-4/6")} />
        </div>
      </div>
    </div>
  );
}

export function SwipeCardSkeleton() {
  return (
    <div
      aria-busy="true"
      aria-label="Chargement"
      className="flex h-full items-center justify-center gap-4"
    >
      <div
        className={cn(
          pulse,
          "rounded-card hidden aspect-[2/3] h-[55%] opacity-50 sm:block",
        )}
      />
      <div className={cn(pulse, "rounded-card aspect-[2/3] h-[80%]")} />
      <div
        className={cn(
          pulse,
          "rounded-card hidden aspect-[2/3] h-[55%] opacity-50 sm:block",
        )}
      />
    </div>
  );
}
