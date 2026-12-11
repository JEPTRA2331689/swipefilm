"use client";

import { useEffect, useId, useMemo, useRef, useState } from "react";
import Image from "next/image";
import { X, Check } from "lucide-react";
import { cn, tmdbImage } from "@/lib/utils";
import { type RequestStatusCode } from "@/features/catalog/api";
import { RequestStatusBadge } from "@/components/ui/Badges";
import { Button, IconButton } from "@/components/ui/Button";
import type { Series, SeriesSeason } from "@/types";

export interface SeriesRequestSubmitOptions {
  seasonNumbers: number[];
}

interface SeriesRequestModalProps {
  series: Series;
  seasons: SeriesSeason[];
  seasonsLoading: boolean;
  submitting: boolean;
  error?: string | null;
  onSubmit: (opts: SeriesRequestSubmitOptions) => void;
  onClose: () => void;
}

function SeasonCheckbox({
  checked,
  label,
  onClick,
}: {
  checked: boolean;
  label: string;
  onClick?: () => void;
}) {
  return (
    <button
      type="button"
      role="checkbox"
      aria-checked={checked}
      aria-label={label}
      onClick={onClick}
      className="focus-visible:ring-accent -m-1 flex size-6 cursor-pointer items-center justify-center focus-visible:ring-2 focus-visible:outline-none"
    >
      <span
        className={cn(
          "flex size-4 items-center justify-center border",
          checked
            ? "border-accent bg-accent"
            : "border-border-strong bg-transparent",
        )}
      >
        {checked && <Check className="size-2.5 text-white" aria-hidden />}
      </span>
    </button>
  );
}

// Modal de requête série façon Overseerr : backdrop + titre en en-tête,
// tableau de saisons (checkbox + statut), un seul bouton de soumission.
// Qualité et dossier : réglages par défaut de Seerr.
export function SeriesRequestModal({
  series,
  seasons,
  seasonsLoading,
  submitting,
  error,
  onSubmit,
  onClose,
}: SeriesRequestModalProps) {
  const titleId = useId();
  const dialogRef = useRef<HTMLDialogElement>(null);

  // <dialog> natif : Échap, focus enfermé et page inerte derrière. On le ferme
  // avant de le retirer du DOM pour que le navigateur rende le focus.
  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;
    dialog.showModal();
    return () => dialog.close();
  }, []);

  const [selected, setSelected] = useState<Set<number>>(new Set());
  const selectableSeasons = useMemo(
    () => seasons.filter((s) => !s.isAvailable && s.requestStatus === null),
    [seasons],
  );
  const allSelected =
    selectableSeasons.length > 0 &&
    selectableSeasons.every((s) => selected.has(s.seasonNumber));

  function toggleSeason(season: SeriesSeason) {
    if (season.isAvailable || season.requestStatus !== null) return;
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(season.seasonNumber)) next.delete(season.seasonNumber);
      else next.add(season.seasonNumber);
      return next;
    });
  }

  function toggleAll() {
    setSelected(
      allSelected
        ? new Set()
        : new Set(selectableSeasons.map((s) => s.seasonNumber)),
    );
  }

  function handleSubmit() {
    onSubmit({ seasonNumbers: Array.from(selected) });
  }

  const backdrop = series.backdropPath
    ? tmdbImage(series.backdropPath, "w1280")
    : null;
  const submitLabel =
    selected.size > 0
      ? `Demander ${selected.size} saison${selected.size > 1 ? "s" : ""}`
      : "Demander la série";

  return (
    <dialog
      ref={dialogRef}
      aria-labelledby={titleId}
      // L'évènement close est asynchrone : on ignore celui d'un dialog rouvert
      // entre-temps (double montage de React en développement).
      onClose={(e) => {
        if (!e.currentTarget.open) onClose();
      }}
      // Le contenu couvre tout le dialog : une cible égale au dialog lui-même
      // est donc un clic sur le fond.
      onClick={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
      className="text-text-primary m-auto w-[calc(100%-2rem)] max-w-2xl bg-transparent backdrop:bg-black/60 backdrop:backdrop-blur-sm"
    >
      <div className="border-border bg-bg-primary overflow-hidden border shadow-xl">
        {/* ── Header : backdrop + titre ── */}
        <div className="bg-surface relative h-36 w-full flex-shrink-0 overflow-hidden">
          {backdrop && (
            <Image
              src={backdrop}
              alt=""
              fill
              sizes="672px"
              className="object-cover"
              aria-hidden
            />
          )}
          <div className="from-bg-primary via-bg-primary/70 absolute inset-0 bg-gradient-to-t to-transparent" />
          <IconButton
            variant="dark"
            className="absolute top-3 right-3 bg-black/40 hover:bg-black/60"
            onClick={onClose}
            aria-label="Fermer"
          >
            <X className="size-4" aria-hidden />
          </IconButton>
          <div className="absolute right-14 bottom-3 left-4">
            <p className="text-text-secondary text-caption tracking-widest uppercase">
              Demander
            </p>
            <h1
              id={titleId}
              className="text-text-primary truncate text-lg font-bold"
            >
              {series.title}
            </h1>
          </div>
        </div>

        {/* ── Corps scrollable ── */}
        <div className="max-h-[55vh] overflow-y-auto">
          <div className="p-4">
            {seasonsLoading ? (
              <div className="text-text-secondary flex items-center justify-center gap-2 py-6 text-sm">
                <div className="border-accent h-4 w-4 animate-spin border-2 border-t-transparent" />
                Chargement des saisons…
              </div>
            ) : seasons.length === 0 ? (
              <p className="text-text-secondary py-6 text-center text-sm">
                Aucune saison trouvée.
              </p>
            ) : (
              <div className="border-border overflow-hidden border">
                <table className="w-full text-sm">
                  <thead className="bg-surface">
                    <tr>
                      <th className="w-10 px-3 py-2">
                        {selectableSeasons.length > 0 && (
                          <SeasonCheckbox
                            checked={allSelected}
                            label="Toutes les saisons"
                            onClick={toggleAll}
                          />
                        )}
                      </th>
                      <th className="text-text-secondary text-caption px-3 py-2 text-left font-semibold tracking-wider uppercase">
                        Saison
                      </th>
                      <th className="text-text-secondary text-caption px-3 py-2 text-left font-semibold tracking-wider uppercase">
                        Épisodes
                      </th>
                      <th className="text-text-secondary text-caption px-3 py-2 text-left font-semibold tracking-wider uppercase">
                        Statut
                      </th>
                    </tr>
                  </thead>
                  <tbody className="divide-border divide-y">
                    {seasons.map((season) => {
                      const selectable =
                        !season.isAvailable && season.requestStatus === null;
                      const isSelected = selected.has(season.seasonNumber);
                      const statusCode: RequestStatusCode = season.isAvailable
                        ? 4
                        : ((season.requestStatus as RequestStatusCode | null) ??
                          -1);

                      return (
                        <tr
                          key={season.seasonNumber}
                          onClick={() => toggleSeason(season)}
                          className={cn(
                            selectable
                              ? "hover:bg-surface/60 cursor-pointer"
                              : "",
                            isSelected && "bg-accent/5",
                          )}
                        >
                          <td className="px-3 py-2">
                            {selectable && (
                              // Pas d'onClick : le clic remonte à la ligne.
                              <SeasonCheckbox
                                checked={isSelected}
                                label={`Saison ${season.seasonNumber}`}
                              />
                            )}
                          </td>
                          <td className="text-text-primary px-3 py-2 font-medium">
                            Saison {season.seasonNumber}
                          </td>
                          <td className="text-text-secondary px-3 py-2">
                            {season.episodeCount} épisode
                            {season.episodeCount > 1 ? "s" : ""}
                          </td>
                          <td className="px-3 py-2">
                            <RequestStatusBadge statusCode={statusCode} />
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>

        {error && (
          <p
            role="alert"
            className="bg-error/10 border-error/30 text-error border-t px-4 py-3 text-sm"
          >
            {error}
          </p>
        )}

        {/* ── Footer ── */}
        <div className="border-border bg-surface flex justify-end gap-2 border-t px-4 py-3">
          <Button
            variant="ghost"
            size="sm"
            className="px-3 py-1.5"
            onClick={onClose}
          >
            Annuler
          </Button>
          <Button
            variant="accent-soft"
            size="sm"
            className="px-3 py-1.5"
            onClick={handleSubmit}
            disabled={submitting || seasonsLoading}
          >
            {submitting ? "Envoi…" : submitLabel}
          </Button>
        </div>
      </div>
    </dialog>
  );
}
