"use client";

import { useSyncExternalStore } from "react";
import { CircleCheck, TriangleAlert, X } from "lucide-react";
import { cn } from "@/lib/utils";

// États « erreur » et « succès » d'une action (pas d'un écran : ceux-là
// passent par ErrorState/EmptyState). Store module-level pour pouvoir
// appeler toast.error() depuis n'importe quel handler, sans contexte.

type ToastKind = "error" | "success";
interface ToastItem {
  id: number;
  kind: ToastKind;
  message: string;
  action?: { label: string; onClick: () => void };
}

let items: ToastItem[] = [];
let nextId = 1;
const listeners = new Set<() => void>();

function emit() {
  for (const l of listeners) l();
}

function dismiss(id: number) {
  items = items.filter((t) => t.id !== id);
  emit();
}

function push(kind: ToastKind, message: string, action?: ToastItem["action"]) {
  // Même message déjà affiché : on ne l'empile pas (ex. plusieurs swipes ratés).
  if (items.some((t) => t.message === message)) return;
  const id = nextId++;
  items = [...items.slice(-2), { id, kind, message, action }];
  emit();
  setTimeout(() => dismiss(id), kind === "error" ? 6000 : 3000);
}

export const toast = {
  error: (message: string, action?: ToastItem["action"]) =>
    push("error", message, action),
  success: (message: string) => push("success", message),
};

function subscribe(l: () => void) {
  listeners.add(l);
  return () => listeners.delete(l);
}

const empty: ToastItem[] = [];

export function Toaster() {
  const list = useSyncExternalStore(
    subscribe,
    () => items,
    () => empty,
  );

  return (
    <div
      className="pointer-events-none fixed inset-x-0 top-16 z-50 flex flex-col items-center gap-2 px-4"
      // Les erreurs passent par role="alert" sur l'item ; ici le conteneur
      // annonce les succès sans interrompre le lecteur d'écran.
      aria-live="polite"
    >
      {list.map((t) => (
        <div
          key={t.id}
          role={t.kind === "error" ? "alert" : "status"}
          className={cn(
            "bg-surface-alt border-border text-text-primary pointer-events-auto flex w-full max-w-sm items-center gap-3 border px-4 py-3 text-sm shadow-lg",
            t.kind === "error" && "border-error/40",
          )}
        >
          {t.kind === "error" ? (
            <TriangleAlert
              className="text-error size-4 flex-shrink-0"
              aria-hidden
            />
          ) : (
            <CircleCheck
              className="text-success size-4 flex-shrink-0"
              aria-hidden
            />
          )}
          <span className="flex-1">{t.message}</span>
          {t.action && (
            <button
              type="button"
              onClick={() => {
                t.action!.onClick();
                dismiss(t.id);
              }}
              className="text-accent-light hover:text-accent focus-visible:ring-accent min-h-11 px-2 font-medium focus-visible:ring-2 focus-visible:outline-none"
            >
              {t.action.label}
            </button>
          )}
          <button
            type="button"
            onClick={() => dismiss(t.id)}
            aria-label="Fermer"
            className="text-text-muted hover:text-text-primary focus-visible:ring-accent -me-2 flex size-11 items-center justify-center focus-visible:ring-2 focus-visible:outline-none"
          >
            <X className="size-4" aria-hidden />
          </button>
        </div>
      ))}
    </div>
  );
}
