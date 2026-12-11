import { cva, type VariantProps } from "class-variance-authority";
import {
  type AnchorHTMLAttributes,
  type ButtonHTMLAttributes,
  type ReactNode,
  Children,
  forwardRef,
  isValidElement,
} from "react";
import { cn } from "@/lib/utils";

// ✅ class-variance-authority — convention standard côté composants Tailwind
// (celle de shadcn/ui) pour des variants/tailles, plutôt qu'un Record<...>
// écrit à la main. buttonVariants() est réutilisé tel quel par ButtonLink
// pour qu'un <a> stylé comme un bouton n'ait jamais à dupliquer les classes.
// ✅ Alignement optique (zalodias.com/notes/optical-alignment) : une icône
// embarque une marge vide autour de son tracé, donc à padding égal le côté
// icône paraît plus large que le côté texte. On rapproche l'icône du bord de
// 0.25em (≈3.5px en text-sm) — en em pour suivre la taille du bouton, et en
// marge négative pour rester juste quand un appel surcharge le padding (px-3…).
// data-icon-start/end est posé par iconEdges() ; <svg> seulement : un Spinner
// (span sans marge vide) n'est pas décalé.
const opticalIcon =
  "data-[icon-start]:[&>svg:first-child]:-ms-[0.25em] data-[icon-end]:[&>svg:last-child]:-me-[0.25em]";

/**
 * Icône en tête et/ou en fin d'un libellé. CSS ne voit pas les nœuds texte
 * (:only-child ignore « <Icon /> Texte »), d'où la détection côté React.
 * Un bouton icône seule n'est pas concerné : son padding reste symétrique.
 */
function iconEdges(children: ReactNode) {
  const items = Children.toArray(children).filter(
    (c) => !(typeof c === "string" && !c.trim()),
  );
  const isIcon = (c: unknown) =>
    isValidElement(c) && typeof c.type !== "string";
  return {
    "data-icon-start": items.length > 1 && isIcon(items[0]) ? "" : undefined,
    "data-icon-end":
      items.length > 1 && isIcon(items[items.length - 1]) ? "" : undefined,
  };
}

export const buttonVariants = cva(
  cn(
    "touch-target inline-flex cursor-pointer items-center justify-center gap-2 font-body font-medium tracking-wide transition-all duration-150 disabled:pointer-events-none disabled:opacity-40",
    opticalIcon,
  ),
  {
    variants: {
      variant: {
        primary:
          "bg-primary text-on-primary hover:brightness-110 active:scale-[0.98]",
        outline:
          "border border-accent bg-transparent text-accent hover:bg-accent/10 active:scale-[0.98]",
        ghost:
          "bg-transparent text-text-secondary hover:bg-surface-alt/50 hover:text-text-primary active:scale-[0.98]",
        // ✅ Like/Dislike pleine couleur (fiche film/série) — fond plein +
        // texte noir gras, contraste volontairement fort plutôt que teinté.
        like: "bg-swipe-like text-black hover:brightness-105 active:scale-[0.97]",
        skip: "bg-swipe-skip text-black hover:brightness-105 active:scale-[0.97]",
        // ✅ Bouton neutre bordé — settings (Sync, Annuler...), pagination
        secondary:
          "border border-border bg-surface text-text-secondary hover:bg-surface-alt/60 hover:text-text-primary active:scale-[0.98]",
        // ✅ Actions destructives — supprimer, refuser
        danger:
          "border border-error/30 bg-error/10 text-error hover:bg-error/20 active:scale-[0.98]",
        // ✅ Accent doux — Requêter/Approuver/actions secondaires mises en avant
        "accent-soft":
          "border border-accent/40 bg-accent/10 text-accent hover:bg-accent/20 active:scale-[0.98]",
      },
      size: {
        sm: "px-4 py-2 text-sm",
        md: "px-6 py-3.5 text-button",
        lg: "px-8 py-4 text-base",
      },
    },
    defaultVariants: { variant: "primary", size: "md" },
  },
);

export interface ButtonProps
  extends
    ButtonHTMLAttributes<HTMLButtonElement>,
    VariantProps<typeof buttonVariants> {}

export const Button = forwardRef<HTMLButtonElement, ButtonProps>(
  ({ className, variant, size, children, ...props }, ref) => {
    return (
      <button
        ref={ref}
        className={cn(buttonVariants({ variant, size }), className)}
        {...iconEdges(children)}
        {...props}
      >
        {children}
      </button>
    );
  },
);
Button.displayName = "Button";

// ── ButtonLink — même style que Button mais rend un vrai <a> (lien externe,
// navigation) — évite d'imbriquer un <button> dans un <a> ou l'inverse ──

export interface ButtonLinkProps
  extends
    AnchorHTMLAttributes<HTMLAnchorElement>,
    VariantProps<typeof buttonVariants> {}

export const ButtonLink = forwardRef<HTMLAnchorElement, ButtonLinkProps>(
  ({ className, variant, size, children, ...props }, ref) => {
    return (
      <a
        ref={ref}
        className={cn(buttonVariants({ variant, size }), className)}
        {...iconEdges(children)}
        {...props}
      >
        {children}
      </a>
    );
  },
);
ButtonLink.displayName = "ButtonLink";

// ── IconButton — bouton carré icône seule (approuver/refuser/annuler/son/
// pagination) — remplace les ActionBtn/boutons carrés dupliqués partout ──

export const iconButtonVariants = cva(
  "touch-target-icon flex flex-shrink-0 cursor-pointer items-center justify-center transition-[color,background-color,transform] active:scale-95 disabled:pointer-events-none disabled:opacity-40",
  {
    variants: {
      variant: {
        neutral:
          "border border-border text-text-secondary hover:bg-surface-alt hover:text-text-primary",
        success: "border border-success/30 text-success hover:bg-success/15",
        danger: "border border-error/30 text-error hover:bg-error/15",
        // ✅ Sur backdrop/vidéo (bouton mute du carrousel/modal bande-annonce)
        dark: "bg-black/50 text-white/80 backdrop-blur-sm hover:bg-black/70 hover:text-white",
      },
      size: {
        sm: "h-8 w-8 text-base",
        md: "h-9 w-9 text-lg",
      },
    },
    defaultVariants: { variant: "neutral", size: "sm" },
  },
);

export interface IconButtonProps
  extends
    ButtonHTMLAttributes<HTMLButtonElement>,
    VariantProps<typeof iconButtonVariants> {}

export const IconButton = forwardRef<HTMLButtonElement, IconButtonProps>(
  ({ className, variant, size, children, ...props }, ref) => {
    return (
      <button
        ref={ref}
        className={cn(iconButtonVariants({ variant, size }), className)}
        {...props}
      >
        {children}
      </button>
    );
  },
);
IconButton.displayName = "IconButton";
