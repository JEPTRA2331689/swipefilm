"use client";

import Image from "next/image";
import Link from "next/link";
import { Clapperboard, Calendar, Check, X, Plus, Trash2 } from "lucide-react";
import { cn, tmdbImage } from "@/lib/utils";
import { statusFromCode, requestMedia } from "@/features/catalog/api";
import type { MovieRequest } from "@/features/catalog/api";
import {
  getStatusConfig,
  Pill,
  RequestStatusBadge,
} from "@/components/ui/Badges";
import { IconButton, Button } from "@/components/ui/Button";

interface MovieRequestCardProps {
  request: MovieRequest;
  isManager?: boolean;
  forcedVariant?: "available" | "pending" | "downloading";
  onApprove?: (id: string) => void;
  onDecline?: (id: string) => void;
  onCancel?: (id: string) => void;
  onRequest?: () => void;
  /** Retirer le titre de « Ma liste » — dans la colonne d'actions plutôt
      qu'en surimpression, où il masquait le badge de statut. */
  onRemove?: () => void;
  requesting?: boolean;
  className?: string;
}

// ── Card ─────────────────────────────────────────────────────────

export function MovieRequestCard({
  request,
  isManager = false,
  forcedVariant,
  onApprove,
  onDecline,
  onCancel,
  onRequest,
  onRemove,
  requesting = false,
  className,
}: MovieRequestCardProps) {
  const media = requestMedia(request);
  const poster = tmdbImage(media.posterPath, "w185");
  const backdrop = tmdbImage(media.posterPath, "w500");
  const status = getStatusConfig(request.status, forcedVariant);
  const isPending =
    forcedVariant === "pending" || statusFromCode(request.status) === "pending";

  const requestedDate = new Date(request.requestedAt).toLocaleDateString(
    "fr-FR",
    {
      day: "numeric",
      month: "short",
      year: "numeric",
    },
  );

  const requester = request.requestedBy;
  const href =
    media.contentType === "series"
      ? `/series/${media.id}`
      : `/movie/${media.id}`;

  return (
    <div
      className={cn(
        "border-border bg-surface relative flex overflow-hidden border",
        "min-h-[200px]",
        className,
      )}
    >
      {/* ── Backdrop flouté ── */}
      {backdrop && (
        <div className="pointer-events-none absolute inset-0 overflow-hidden">
          <Image
            src={backdrop}
            alt=""
            fill
            sizes="100vw"
            className="scale-110 object-cover opacity-[0.56] blur-sm"
            aria-hidden
          />
          <div className="from-surface via-surface/95 to-surface/80 absolute inset-0 bg-gradient-to-r" />
        </div>
      )}

      {/* ── Bande de statut (gauche) ── */}
      <div className={cn("w-1 flex-shrink-0 self-stretch", status.stripe)} />

      {/* ── Poster ── */}
      <Link
        href={href}
        className="bg-surface-alt border-border/60 relative my-3 mr-0 ml-3 aspect-[2/3] h-50 flex-shrink-0 overflow-hidden border shadow-md"
      >
        {poster ? (
          <Image
            src={poster}
            alt={media.title}
            fill
            sizes="152px"
            className="object-cover"
          />
        ) : (
          <div className="flex h-full w-full items-center justify-center">
            <Clapperboard className="text-text-secondary size-5" />
          </div>
        )}
      </Link>

      {/* ── Contenu ── */}
      <div className="relative flex min-w-0 flex-1 flex-col justify-start gap-1.5 px-4 py-3">
        {/* Titre */}
        <Link href={href} className="hover:text-accent max-w-full min-w-0">
          <p className="text-text-primary line-clamp-2 text-sm leading-tight font-semibold sm:line-clamp-1 sm:text-base">
            {media.title}
          </p>
        </Link>

        {/* Mobile : le badge passe sous le titre — dans la colonne de droite
            il ne laissait plus de place au titre. */}
        <div className="sm:hidden">
          <RequestStatusBadge
            statusCode={request.status}
            forced={forcedVariant}
          />
        </div>

        {/* Meta : type + date */}
        <div className="text-text-secondary flex flex-wrap items-center gap-2 text-xs">
          <Pill>{media.contentType === "movie" ? "Film" : "Série"}</Pill>
          <span className="flex items-center gap-1">
            <Calendar className="size-4" />
            {requestedDate}
          </span>
        </div>

        {/* Demandé par */}
        {requester?.displayName && (
          <div className="text-text-secondary flex items-center gap-1.5 text-xs">
            <div className="bg-accent/20 border-accent/30 flex h-4 w-4 flex-shrink-0 items-center justify-center border">
              {requester.avatarUrl ? (
                <Image
                  src={requester.avatarUrl}
                  alt={requester.displayName}
                  width={16}
                  height={16}
                  className="object-cover"
                />
              ) : (
                <span className="text-accent text-micro font-bold">
                  {requester.displayName[0].toUpperCase()}
                </span>
              )}
            </div>
            <span>{requester.displayName}</span>
          </div>
        )}
      </div>

      {/* ── Actions (droite) ── */}
      <div className="relative flex flex-shrink-0 flex-col items-end justify-end gap-2 px-3 py-3 sm:justify-between sm:px-4">
        {/* Badge de statut (sm+) */}
        <div className="hidden sm:block">
          <RequestStatusBadge
            statusCode={request.status}
            forced={forcedVariant}
          />
        </div>

        {/* Boutons d'action */}
        <div className="flex items-center gap-1.5">
          {onRemove && (
            <IconButton
              variant="neutral"
              size="md"
              onClick={onRemove}
              title="Retirer de ma liste"
              aria-label="Retirer de ma liste"
              // Zone tactile de 44px autour du bouton de 36px.
              className="relative after:absolute after:-inset-1 after:content-['']"
            >
              <Trash2 className="size-4" aria-hidden />
            </IconButton>
          )}
          {isPending && isManager && (
            <>
              <IconButton
                variant="success"
                onClick={() => onApprove?.(request.id)}
                title="Approuver"
              >
                <Check className="size-4" />
              </IconButton>
              <IconButton
                variant="danger"
                onClick={() => onDecline?.(request.id)}
                title="Refuser"
              >
                <X className="size-4" />
              </IconButton>
            </>
          )}

          {isPending && !isManager && onCancel && (
            <IconButton
              variant="neutral"
              onClick={() => onCancel(request.id)}
              title="Annuler"
            >
              <X className="size-4" />
            </IconButton>
          )}

          {onRequest && !isPending && (
            <Button
              variant="accent-soft"
              size="sm"
              className="px-3 py-1.5 text-xs"
              onClick={onRequest}
              disabled={requesting}
            >
              {requesting ? (
                <span className="h-3 w-3 animate-spin border-2 border-current border-t-transparent" />
              ) : (
                <Plus className="size-4" />
              )}
              {requesting ? "Envoi…" : "Demander"}
            </Button>
          )}
        </div>
      </div>
    </div>
  );
}
