"use client";

import { actionError } from "@/lib/api";
import { toast } from "@/shared/ui/Toaster";
import { useState, useEffect } from "react";
import Image from "next/image";
import { useRouter } from "next/navigation";
import { motion } from "framer-motion";
import {
  ArrowLeft,
  CircleCheck,
  PlusCircle,
  PlayCircle,
  Star,
} from "lucide-react";
import { TopNav } from "@/components/layout/TopNav";
import { DetailSkeleton, ErrorState } from "@/components/ui/States";
import { useSeriesDetail } from "@/hooks/useSeriesDetail";
import { useSeriesSeasons } from "@/hooks/useSeriesSeasons";
import { useStaticRouteId } from "@/hooks/useStaticRouteId";
import { api, friendlyError } from "@/lib/api";
import { cn, releaseYear, tmdbImage } from "@/lib/utils";
import {
  createRequest,
  getRequestBySeries,
  isClosedRequest,
} from "@/features/catalog/api";
import { useSeerrStatus } from "@/features/seerr/useSeerrStatus";
import { useAuth } from "@/features/auth/AuthContext";
import { Permission } from "@/lib/permissions";
import {
  SeriesRequestModal,
  type SeriesRequestSubmitOptions,
} from "@/features/catalog/components/SeriesRequestModal";
import { SimilarMedia } from "@/features/catalog/components/SimilarMedia";
import { Button, ButtonLink } from "@/components/ui/Button";
import { AvailabilityDot, Pill } from "@/components/ui/Badges";
import {
  TrailerButton,
  TrailerLayer,
  useDetailTrailer,
} from "@/features/catalog/components/DetailTrailer";
import { SwipeActionButtons } from "@/components/movie/SwipeActionButtons";
import type { SeriesSeason } from "@/types";

export default function SeriesDetailClient() {
  const id = useStaticRouteId();
  const router = useRouter();
  const { series, loading, error, reload } = useSeriesDetail(id);
  const trailer = useDetailTrailer("series", series?.id);
  const {
    seasons,
    loading: seasonsLoading,
    refresh: reloadSeasons,
  } = useSeriesSeasons(id);
  const { hasPermission } = useAuth();
  const seerr = useSeerrStatus();
  const canRequest =
    hasPermission(Permission.CanRequest) && !!seerr?.isConfigured;

  const [swipeState, setSwipeState] = useState<"idle" | "liked" | "disliked">(
    "idle",
  );
  const [requesting, setRequesting] = useState(false);
  const [requested, setRequested] = useState(false);
  const [showRequestModal, setShowRequestModal] = useState(false);
  const [requestError, setRequestError] = useState<string | null>(null);

  async function handleSwipe(direction: "Right" | "Left") {
    if (!series) return;
    setSwipeState(direction === "Right" ? "liked" : "disliked");
    try {
      await api.post("/api/swipe", {
        seriesId: series.id,
        direction: direction === "Right" ? 1 : 0,
        durationMs: 2000,
        context: 0,
      });
    } catch (err) {
      setSwipeState("idle");
      toast.error(actionError(err, "Ton avis n'a pas été enregistré."), {
        label: "Réessayer",
        onClick: () => handleSwipe(direction),
      });
    }
  }

  async function handleRequest(opts: SeriesRequestSubmitOptions) {
    if (!series) return;
    setRequesting(true);
    setRequestError(null);
    try {
      await createRequest({
        seriesId: series.id,
        seasonNumbers:
          opts.seasonNumbers.length > 0 ? opts.seasonNumbers : undefined,
      });
      // Quelques saisons seulement : les autres restent demandables.
      if (opts.seasonNumbers.length === 0) setRequested(true);
      setShowRequestModal(false);
      reloadSeasons();
    } catch (err) {
      setRequestError(
        friendlyError(err, "La demande a échoué. Réessaie dans un instant."),
      );
    } finally {
      setRequesting(false);
    }
  }

  // Vérifie si une requête existe déjà pour cette série
  useEffect(() => {
    if (!series?.tmdbId) return;
    getRequestBySeries(series.tmdbId).then((r) => {
      // Série entière demandée par le foyer ; sinon d'autres saisons restent demandables.
      if (r && !isClosedRequest(r.status) && !r.seasonNumbers?.length)
        setRequested(true);
    });
  }, [series?.tmdbId]);

  if (loading) {
    return (
      <div className="bg-bg-primary min-h-screen">
        <TopNav />
        <DetailSkeleton />
      </div>
    );
  }

  if (error || !series) {
    return (
      <div className="bg-bg-primary min-h-screen">
        <TopNav />
        <ErrorState
          className="min-h-[60vh]"
          message={error ?? "Série introuvable."}
          onRetry={error ? reload : undefined}
          action={
            <Button variant="ghost" size="sm" onClick={() => router.back()}>
              Retour
            </Button>
          }
        />
      </div>
    );
  }

  const poster = tmdbImage(series.posterPath, "w342");
  const backdrop = series.backdropPath
    ? tmdbImage(series.backdropPath, "original")
    : null;
  const year = releaseYear(series.firstAirDate);

  return (
    <div className="bg-bg-primary min-h-screen">
      <TopNav />

      {/* ── Hero backdrop plein-écran ── */}
      <div className="bg-surface relative h-[52vw] max-h-[700px] min-h-[300px] w-full overflow-hidden">
        {backdrop ? (
          <Image
            src={backdrop}
            alt=""
            fill
            sizes="100vw"
            className="object-cover object-top"
            priority
            aria-hidden
          />
        ) : poster ? (
          <Image
            src={poster}
            alt=""
            fill
            sizes="100vw"
            className="scale-110 object-cover object-top opacity-40 blur-md"
            priority
            aria-hidden
          />
        ) : (
          <div className="bg-surface absolute inset-0" />
        )}
        <TrailerLayer trailer={trailer} title={series.title} />
        <div className="to-bg-primary pointer-events-none absolute inset-0 bg-gradient-to-b from-transparent via-transparent" />

        <button
          onClick={() => router.back()}
          className="absolute top-2 left-2 z-10 flex min-h-11 items-center gap-1.5 px-2 text-sm text-white/80 transition-colors hover:text-white"
        >
          <ArrowLeft className="size-4" aria-hidden />
          Retour
        </button>
      </div>

      {/* ── Section identité ── */}
      <div className="-mt-24 px-4 sm:px-8 md:px-16 lg:px-24">
        <div className="relative z-10 flex flex-col items-start gap-5 sm:flex-row md:gap-10 lg:gap-20">
          {/* Poster */}
          {poster && (
            <div className="w-1/3 flex-shrink-0 sm:w-1/6">
              <div className="relative aspect-[2/3] overflow-hidden border border-white/10 shadow-xl">
                <Image
                  src={poster}
                  alt={series.title}
                  fill
                  sizes="fill"
                  className="object-cover"
                />
              </div>
            </div>
          )}

          {/* Titre + sous-titre + actions */}
          <div className="w-full min-w-0 flex-1 pt-3">
            <div className="flex flex-wrap items-center gap-3">
              <h1 className="font-display text-text-primary text-2xl leading-tight font-bold tracking-wide uppercase sm:text-3xl md:text-6xl">
                {series.title}
              </h1>
              {series.certification && (
                <Pill className="rounded-input font-semibold">
                  {series.certification}
                </Pill>
              )}
            </div>

            {/* Erreur requête */}
            {requestError && (
              <p role="alert" className="text-error mt-2 text-sm">
                {requestError}
              </p>
            )}

            {/* Actions inline */}
            <div className="mt-3 flex flex-wrap gap-2 p-3">
              <SwipeActionButtons
                swipeState={swipeState}
                onSwipe={handleSwipe}
                className="text-fluid-label"
              />

              <TrailerButton trailer={trailer} />

              {!series.isAvailable && canRequest && (
                <Button
                  variant={requested ? "accent-soft" : "secondary"}
                  onClick={() => setShowRequestModal(true)}
                  disabled={requesting || requested}
                  className="text-fluid-label rounded-button gap-1.5 px-4 py-1.5"
                >
                  {requested ? (
                    <CircleCheck className="size-4" />
                  ) : (
                    <PlusCircle className="size-4" />
                  )}
                  {requested ? "Demandé" : requesting ? "Envoi…" : "Demander"}
                </Button>
              )}

              {series.jellyfinUrl && (
                <ButtonLink
                  variant="secondary"
                  href={series.jellyfinUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="text-fluid-label rounded-button btn-jellyfin gap-1.5 px-4 py-1.5"
                >
                  <PlayCircle className="size-4" />
                  Ouvrir dans Jellyfin
                </ButtonLink>
              )}

              {series.plexUrl && (
                <ButtonLink
                  variant="secondary"
                  href={series.plexUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="text-fluid-label rounded-button btn-plex gap-1.5 px-4 py-1.5"
                >
                  <PlayCircle className="size-4" />
                  Ouvrir dans Plex
                </ButtonLink>
              )}
            </div>

            <div className=" ">
              <div className="border-border/40 mt-6 border-t" />

              {/* ── Details + Cast ── */}
              <div className="mt-6 flex flex-col gap-8 sm:flex-row">
                {/* Colonne Details */}
                <div className="w-full sm:w-1/2">
                  <p className="font-body text-fluid-heading text-text-primary mb-4 font-semibold">
                    Détails
                  </p>
                  <dl className="space-y-3">
                    <DetailRow label="Année">{year ?? "—"}</DetailRow>
                    <DetailRow label="Saisons">
                      {series.numberOfSeasons > 0
                        ? series.numberOfSeasons
                        : "—"}
                    </DetailRow>
                    <DetailRow label="Épisodes">
                      {series.numberOfEpisodes > 0
                        ? series.numberOfEpisodes
                        : "—"}
                    </DetailRow>
                    <DetailRow label="Note TMDB">
                      <span className="flex items-center gap-1">
                        <RatingStars rating={series.tmdbRating} />
                        <span className="text-text-secondary ml-1 text-xs">
                          {series.tmdbRating.toFixed(1)}/10
                        </span>
                      </span>
                    </DetailRow>
                    <DetailRow label="Statut">
                      <Pill
                        variant={
                          series.isAvailable ? "available" : "unavailable"
                        }
                      >
                        {series.isAvailable ? "Disponible" : "Non disponible"}
                      </Pill>
                    </DetailRow>
                    {series.streamingProviders &&
                      series.streamingProviders.length > 0 && (
                        <DetailRow label="Aussi sur">
                          {series.streamingProviders.join(", ")}
                        </DetailRow>
                      )}
                    {series.genres?.length > 0 && (
                      <DetailRow label="Genres">
                        <div className="flex flex-wrap gap-1.5">
                          {series.genres.map((g) => (
                            <Pill key={g} variant="accent">
                              {g}
                            </Pill>
                          ))}
                        </div>
                      </DetailRow>
                    )}
                    {series.createdBy?.length > 0 && (
                      <DetailRow label="Créateurs">
                        {series.createdBy.join(", ")}
                      </DetailRow>
                    )}
                  </dl>
                </div>

                {/* Colonne Cast */}
                {series.castTop10?.length > 0 && (
                  <div className="w-full sm:w-1/2">
                    <p className="font-body text-fluid-heading text-text-primary mb-4 font-semibold">
                      Casting
                    </p>
                    <div className="space-y-3">
                      {series.castTop10.slice(0, 5).map((name) => (
                        <div key={name} className="flex items-center gap-2.5">
                          <div className="size-fluid-avatar bg-surface border-border/60 relative aspect-square flex-shrink-0 overflow-hidden border shadow-sm">
                            <div className="text-text-secondary flex h-full items-center justify-center text-xs font-medium">
                              {name[0]}
                            </div>
                          </div>
                          <p className="text-fluid-cast text-text-primary truncate leading-tight font-medium">
                            {name}
                          </p>
                        </div>
                      ))}
                    </div>
                  </div>
                )}
              </div>
              <div className="border-border/40 mt-8 border-t" />
            </div>
          </div>
        </div>

        {/* ── Synopsis ── */}
        {series.overview && (
          <div className="mt-8">
            <p className="font-display text-fluid-heading text-text-primary mb-3">
              Synopsis
            </p>
            <p className="text-fluid-body text-text-secondary max-w-6xl leading-relaxed">
              {series.overview}
            </p>
          </div>
        )}

        {/* ── Saisons ── */}
        {(seasonsLoading || seasons.length > 0) && (
          <div className="mt-8">
            <p className="font-display text-fluid-heading text-text-primary mb-4">
              Saisons
            </p>

            {seasonsLoading ? (
              <div className="text-text-secondary flex items-center gap-2 text-sm">
                <div className="border-accent h-4 w-4 animate-spin border-2 border-t-transparent" />
                Chargement des saisons…
              </div>
            ) : (
              <div className="flex scrollbar-none gap-3 overflow-x-auto pb-2">
                {seasons.map((season) => (
                  <SeasonPosterCard
                    key={season.seasonNumber}
                    season={season}
                    fallbackPoster={poster}
                    onClick={
                      canRequest ? () => setShowRequestModal(true) : undefined
                    }
                  />
                ))}
              </div>
            )}
          </div>
        )}

        {/* ── Séries similaires ── */}
        <SimilarMedia
          id={series.id}
          title={series.title}
          contentType="series"
        />

        <div className="border-border/40 mt-8 border-t pb-20" />
      </div>

      {showRequestModal && (
        <SeriesRequestModal
          series={series}
          seasons={seasons}
          seasonsLoading={seasonsLoading}
          submitting={requesting}
          error={requestError}
          onSubmit={handleRequest}
          onClose={() => setShowRequestModal(false)}
        />
      )}
    </div>
  );
}

/* ── Composants internes ── */

function SeasonPosterCard({
  season,
  fallbackPoster,
  onClick,
}: {
  season: SeriesSeason;
  fallbackPoster: string | null;
  onClick?: () => void;
}) {
  const poster = tmdbImage(season.posterPath, "w342") ?? fallbackPoster;

  return (
    <motion.div
      whileHover={onClick ? { y: -4 } : undefined}
      transition={{ duration: 0.18 }}
      onClick={onClick}
      className={cn("w-[130px] flex-shrink-0", onClick && "cursor-pointer")}
    >
      <div className="rounded-card bg-surface-alt relative aspect-[2/3] overflow-hidden">
        {poster ? (
          <Image
            src={poster}
            alt={`Saison ${season.seasonNumber}`}
            fill
            sizes="130px"
            className="object-cover"
          />
        ) : (
          <div className="text-text-secondary flex h-full items-center justify-center p-2 text-center text-xs">
            Saison {season.seasonNumber}
          </div>
        )}

        <div className="absolute inset-0 bg-gradient-to-t from-black/50 via-transparent to-transparent" />

        {/* ✅ Même badge de dispo que MoviePoster — dot en haut à gauche */}
        <div className="absolute top-2 left-2">
          <AvailabilityDot isAvailable={season.isAvailable} />
        </div>
      </div>

      <p className="text-text-primary mt-2 text-center text-xs font-medium">
        Saison {season.seasonNumber}
      </p>
    </motion.div>
  );
}

function DetailRow({
  label,
  children,
}: {
  label: string;
  children: React.ReactNode;
}) {
  return (
    <div className="flex items-start gap-3 p-2">
      <dt className="text-fluid-label text-text-secondary flex-shrink-0 pt-0.5 tracking-wider uppercase">
        {label}
      </dt>
      <dd className="text-fluid-value text-text-primary m-0 flex-1">
        {children}
      </dd>
    </div>
  );
}

function RatingStars({ rating }: { rating: number }) {
  const filled = Math.round(rating / 2);
  return (
    <span className="flex gap-0.5">
      {Array.from({ length: 5 }).map((_, i) => (
        <Star
          key={i}
          className={cn(
            "size-3.5",
            i < filled ? "text-warning" : "text-border",
          )}
          aria-hidden
        />
      ))}
    </span>
  );
}
