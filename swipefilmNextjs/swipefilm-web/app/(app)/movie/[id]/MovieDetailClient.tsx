"use client";

import { actionError } from "@/lib/api";
import { toast } from "@/shared/ui/Toaster";
import { useState, useEffect } from "react";
import Image from "next/image";
import { useRouter } from "next/navigation";
import {
  ArrowLeft,
  CircleCheck,
  PlusCircle,
  PlayCircle,
  Star,
} from "lucide-react";
import { TopNav } from "@/components/layout/TopNav";
import { DetailSkeleton, ErrorState } from "@/components/ui/States";
import { useMovieDetail } from "@/hooks/useMovieDetail";
import { useStaticRouteId } from "@/hooks/useStaticRouteId";
import { api, friendlyError } from "@/lib/api";
import { cn, formatRuntime, releaseYear, tmdbImage } from "@/lib/utils";
import {
  createRequest,
  getRequestByMovie,
  isClosedRequest,
} from "@/features/catalog/api";
import { useSeerrStatus } from "@/features/seerr/useSeerrStatus";
import { useAuth } from "@/features/auth/AuthContext";
import { Permission } from "@/lib/permissions";
import { SimilarMedia } from "@/features/catalog/components/SimilarMedia";
import { Button, ButtonLink } from "@/components/ui/Button";
import { Pill } from "@/components/ui/Badges";
import {
  TrailerButton,
  TrailerLayer,
  useDetailTrailer,
} from "@/features/catalog/components/DetailTrailer";
import { SwipeActionButtons } from "@/components/movie/SwipeActionButtons";

export default function MovieDetailClient() {
  const id = useStaticRouteId();
  const router = useRouter();
  const { movie, extra, loading, error, reload } = useMovieDetail(id);
  const trailer = useDetailTrailer("movie", movie?.id);
  const { hasPermission } = useAuth();
  const seerr = useSeerrStatus();
  const canRequest =
    hasPermission(Permission.CanRequest) && !!seerr?.isConfigured;

  const [swipeState, setSwipeState] = useState<"idle" | "liked" | "disliked">(
    "idle",
  );
  const [requesting, setRequesting] = useState(false);
  const [requested, setRequested] = useState(false);
  const [requestError, setRequestError] = useState<string | null>(null);

  async function handleSwipe(direction: "Right" | "Left") {
    if (!movie) return;
    setSwipeState(direction === "Right" ? "liked" : "disliked");
    try {
      await api.post("/api/swipe", {
        movieId: movie.id,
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

  // Qualité et dossier : réglages par défaut de Seerr.
  async function handleRequest() {
    if (!movie) return;
    setRequesting(true);
    setRequestError(null);
    try {
      await createRequest({ movieId: movie.id });
      setRequested(true);
    } catch (err) {
      setRequestError(
        friendlyError(err, "La demande a échoué. Réessaie dans un instant."),
      );
    } finally {
      setRequesting(false);
    }
  }
  // Vérifie si une requête existe déjà pour ce film
  useEffect(() => {
    if (!movie?.tmdbId) return;
    getRequestByMovie(movie.tmdbId).then((r) => {
      // Demande du foyer en cours (Seerr n'en accepte qu'une par titre)
      if (r && !isClosedRequest(r.status)) setRequested(true);
    });
  }, [movie?.tmdbId]);

  if (loading) {
    return (
      <div className="bg-bg-primary min-h-screen">
        <TopNav />
        <DetailSkeleton />
      </div>
    );
  }

  if (error || !movie) {
    return (
      <div className="bg-bg-primary min-h-screen">
        <TopNav />
        <ErrorState
          className="min-h-[60vh]"
          message={error ?? "Film introuvable."}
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

  const poster = tmdbImage(movie.posterPath, "w342");
  const backdrop = extra?.backdropPath ?? null;
  const year = releaseYear(movie.releaseDate);
  const runtime = formatRuntime(movie.runtimeMinutes ?? null);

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
        <TrailerLayer trailer={trailer} title={movie.title} />
        <div className="to-bg-primary pointer-events-none absolute inset-0 bg-gradient-to-b from-transparent via-transparent" />

        {/* Bouton retour */}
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
                  alt={movie.title}
                  fill
                  sizes="fill"
                  className="object-cover"
                />
              </div>
            </div>
          )}

          {/* Titre + sous-titre + actions */}
          <div className="w-full min-w-0 flex-1 pt-3">
            <h1 className="font-display text-text-primary text-2xl leading-tight font-bold tracking-wide uppercase sm:text-3xl md:text-6xl">
              {movie.title}
            </h1>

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

              {!movie.isAvailable && canRequest && (
                <Button
                  variant={requested ? "accent-soft" : "secondary"}
                  onClick={handleRequest}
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

              {movie.isAvailable && movie.jellyfinUrl && (
                <ButtonLink
                  variant="secondary"
                  href={movie.jellyfinUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="text-fluid-label rounded-button btn-jellyfin gap-1.5 px-4 py-1.5"
                >
                  <PlayCircle className="size-4" />
                  Ouvrir dans Jellyfin
                </ButtonLink>
              )}

              {movie.isAvailable && movie.plexUrl && (
                <ButtonLink
                  variant="secondary"
                  href={movie.plexUrl}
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
                  <p className="text-fluid-heading text-text-primary mb-4 font-semibold">
                    Détails
                  </p>
                  <dl className="space-y-3">
                    {/* Année + Durée */}
                    <DetailRow label="Année">{year ?? "—"}</DetailRow>
                    <DetailRow label="Durée">{runtime ?? "—"}</DetailRow>
                    {/* Note */}
                    <DetailRow label="Note TMDB">
                      <span className="flex items-center gap-1">
                        <RatingStars rating={movie.tmdbRating} />
                        <span className="text-text-secondary ml-1 text-xs">
                          {movie.tmdbRating.toFixed(1)}/10
                        </span>
                      </span>
                    </DetailRow>
                    {/* Disponibilité */}
                    <DetailRow label="Statut">
                      <Pill
                        variant={
                          movie.isAvailable ? "available" : "unavailable"
                        }
                      >
                        {movie.isAvailable ? "Disponible" : "Non disponible"}
                      </Pill>
                    </DetailRow>
                    {movie.streamingProviders &&
                      movie.streamingProviders.length > 0 && (
                        <DetailRow label="Aussi sur">
                          {movie.streamingProviders.join(", ")}
                        </DetailRow>
                      )}
                    {/* Genres */}
                    {movie.genres?.length > 0 && (
                      <DetailRow label="Genres">
                        <div className="flex flex-wrap gap-1.5">
                          {movie.genres.map((g) => (
                            <Pill key={g} variant="accent">
                              {g}
                            </Pill>
                          ))}
                        </div>
                      </DetailRow>
                    )}
                    {/* Réalisateur */}
                    {extra?.directors && extra.directors.length > 0 && (
                      <DetailRow label="Réalisateur">
                        {extra.directors.join(", ")}
                      </DetailRow>
                    )}
                  </dl>
                </div>

                {/* Colonne Cast */}
                {extra?.cast && extra.cast.length > 0 && (
                  <div className="w-full sm:w-1/2">
                    <p className="text-fluid-heading text-text-primary mb-4 font-semibold">
                      Casting
                    </p>
                    <div className="space-y-3">
                      {extra.cast.slice(0, 5).map((actor) => (
                        <div
                          key={actor.name}
                          className="flex items-center gap-2.5"
                        >
                          <div className="size-fluid-avatar bg-surface border-border/60 relative aspect-square flex-shrink-0 overflow-hidden border shadow-sm">
                            {actor.profilePath ? (
                              <Image
                                src={actor.profilePath}
                                alt={actor.name}
                                fill
                                sizes="fill"
                                className="object-cover"
                              />
                            ) : (
                              <div className="text-text-secondary flex h-full items-center justify-center text-xs font-medium">
                                {actor.name[0]}
                              </div>
                            )}
                          </div>
                          <div className="min-w-0">
                            <p className="text-fluid-cast text-text-primary truncate leading-tight font-medium">
                              {actor.name}
                            </p>
                            {actor.character && (
                              <p className="text-fluid-cast text-text-secondary truncate italic">
                                {actor.character}
                              </p>
                            )}
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>
                )}
              </div>
              {/* ── Ligne séparatrice ── */}
              <div className="border-border/40 mt-8 border-t" />
            </div>
          </div>
        </div>

        {/* ── Ligne séparatrice ── */}

        {/* ── Storyline ── */}
        {movie.overview && (
          <div className="mt-8">
            <p className="text-fluid-heading text-text-primary mb-3 font-semibold">
              Synopsis
            </p>
            <p className="text-fluid-body text-text-secondary max-w-6xl leading-relaxed">
              {movie.overview}
            </p>
          </div>
        )}

        {/* ── Ligne séparatrice ── */}
        <div className="border-border/40 mt-8 border-t" />

        {/* ── Films similaires ── */}
        {movie && (
          <SimilarMedia id={movie.id} title={movie.title} contentType="movie" />
        )}
      </div>
    </div>
  );
}

/* ── Composants internes ── */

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
