"use client";

import { actionError } from "@/lib/api";
import { useState, useEffect, useCallback, useRef } from "react";
import {
  Shuffle,
  CircleCheck,
  Download,
  Globe,
  ThumbsUp,
  ThumbsDown,
  PlayCircle,
  Layers,
  type LucideIcon,
} from "lucide-react";
import { TopNav } from "@/components/layout/TopNav";
import { SwipeFocusRail } from "@/components/movie/SwipeFocusRail";
import { SwipeActionButtons } from "@/components/movie/SwipeActionButtons";
import { FilterChip } from "@/components/ui/FilterChip";
import { Button, ButtonLink } from "@/components/ui/Button";
import {
  EmptyState,
  ErrorState,
  SwipeCardSkeleton,
} from "@/components/ui/States";
import { api, friendlyError } from "@/lib/api";
import { useStreamingProviders } from "@/features/catalog/useStreamingProviders";
import { useAppStore } from "@/lib/store";
import { cn } from "@/lib/utils";
import { toast } from "@/shared/ui/Toaster";
import type { AvailabilityFilter, Movie } from "@/types";

const AVAILABILITY_OPTIONS: {
  value: AvailabilityFilter;
  label: string;
  icon: LucideIcon;
}[] = [
  { value: 0, label: "Mix", icon: Shuffle },
  { value: 1, label: "Disponibles", icon: CircleCheck },
  { value: 2, label: "À découvrir", icon: Download },
];

const AUTO_UPDATE_AFTER = 3; // swipes avant mise à jour profil auto

export default function SwipePage() {
  const user = useAppStore((s) => s.user);
  const [availability, setAvailability] = useState<AvailabilityFilter>(0);
  const [providerId, setProviderId] = useState<number | null>(null);
  const providers = useStreamingProviders();
  const [movies, setMovies] = useState<Movie[]>([]);
  const [activeIndex, setActiveIndex] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [isTmdbFallback, setIsTmdbFallback] = useState(false);
  const [tmdbPage, setTmdbPage] = useState(1);
  const [swipeCount, setSwipeCount] = useState(0);
  const [lastAction, setLastAction] = useState<"like" | "dislike" | null>(null);
  const [profileUpdated, setProfileUpdated] = useState(false);
  const seenIds = useRef<Set<string>>(new Set());
  const swipeStartTime = useRef<number>(Date.now());
  const loadingMoreRef = useRef(false);

  const currentMovie = movies[activeIndex] ?? null;

  // ── Fallback TMDB popular ─────────────────────────────────────
  const loadTmdbPopular = useCallback(async (page = 1) => {
    const data = await api.get<{ posters: Movie[] }>(
      `/api/tmdb/popular?page=${page}`,
    );
    return data.posters;
  }, []);

  // ── Chargement des films ──────────────────────────────────────
  const loadMovies = useCallback(async () => {
    if (!user) return;
    setLoading(true);
    setError(null);
    try {
      const excludeParam =
        seenIds.current.size > 0
          ? `&excludeIds=${[...seenIds.current].join(",")}`
          : "";

      const data = await api.get<Movie[]>(
        `/api/recommendations` +
          `?section=for_you&count=10&availability=${availability}${excludeParam}` +
          (providerId ? `&provider=${providerId}` : ""),
      );

      if (data && data.length > 0) {
        setMovies(data);
        setIsTmdbFallback(false);
      } else {
        // Avec une plateforme choisie, les populaires TMDB sortiraient du catalogue filtré.
        if (providerId) {
          setMovies([]);
          setIsTmdbFallback(false);
          setActiveIndex(0);
          return;
        }
        // Aucune reco → fallback TMDB popular
        const page = 1;
        setTmdbPage(page);
        const popular = await loadTmdbPopular(page);
        setMovies(popular);
        setIsTmdbFallback(true);
      }
      setActiveIndex(0);
    } catch (err) {
      // Avec une plateforme choisie, les populaires TMDB sortiraient du filtre :
      // mieux vaut afficher l'erreur.
      if (providerId) {
        setMovies([]);
        setError(
          friendlyError(err, "Impossible de charger les recommandations."),
        );
        return;
      }
      // Sinon → fallback TMDB ; si lui aussi échoue, l'API est injoignable.
      try {
        const popular = await loadTmdbPopular(1);
        setMovies(popular);
        setIsTmdbFallback(true);
        setTmdbPage(1);
        setActiveIndex(0);
      } catch {
        setMovies([]);
        setError(
          friendlyError(err, "Impossible de charger les recommandations."),
        );
      }
    } finally {
      setLoading(false);
    }
  }, [user, availability, providerId, loadTmdbPopular]);

  // ── Page suivante : ajout en fin de liste, sans squelette ni reset d'index ──
  const appendMovies = useCallback((incoming: Movie[]) => {
    setMovies((prev) => {
      const ids = new Set(prev.map((m) => m.id));
      return [...prev, ...incoming.filter((m) => !ids.has(m.id))];
    });
  }, []);

  const loadMoreMovies = useCallback(async () => {
    if (!user) return;
    const excludeParam =
      seenIds.current.size > 0
        ? `&excludeIds=${[...seenIds.current].join(",")}`
        : "";
    const data = await api.get<Movie[]>(
      `/api/recommendations` +
        `?section=for_you&count=10&availability=${availability}${excludeParam}` +
        (providerId ? `&provider=${providerId}` : ""),
    );
    if (data && data.length > 0) appendMovies(data);
  }, [user, availability, providerId, appendMovies]);

  useEffect(() => {
    seenIds.current.clear();
    setSwipeCount(0);
    loadMovies();
  }, [availability, providerId, loadMovies]);

  // ── Swipe ─────────────────────────────────────────────────────
  const handleSwipe = useCallback(
    async (movie: Movie, direction: "Left" | "Right") => {
      const durationMs = Date.now() - swipeStartTime.current;
      swipeStartTime.current = Date.now();

      setLastAction(direction === "Right" ? "like" : "dislike");
      setTimeout(() => setLastAction(null), 600);

      // Marque comme vu
      seenIds.current.add(String(movie.tmdbId));

      // Avance dans la liste. Les rechargements sont lancés ici et non dans
      // un updater de setState (React peut l'exécuter deux fois).
      const next = activeIndex + 1;
      if (next >= movies.length - 5 && !loadingMoreRef.current) {
        loadingMoreRef.current = true;
        if (isTmdbFallback) {
          const nextPage = tmdbPage + 1;
          setTmdbPage(nextPage);
          loadTmdbPopular(nextPage)
            .then(appendMovies)
            .catch((err) =>
              toast.error(
                actionError(err, "Impossible de charger plus de films."),
              ),
            )
            .finally(() => {
              loadingMoreRef.current = false;
            });
        } else {
          loadMoreMovies()
            .catch((err) =>
              toast.error(
                actionError(err, "Impossible de charger plus de films."),
              ),
            )
            .finally(() => {
              loadingMoreRef.current = false;
            });
        }
      }
      // Pas de retour au début de la liste : on resterait sur un film déjà swipé.
      setActiveIndex(Math.min(next, Math.max(movies.length - 1, 0)));

      const newCount = swipeCount + 1;
      setSwipeCount(newCount);

      // Appel API swipe
      try {
        await api.post("/api/swipe", {
          movieId: movie.id,
          direction: direction === "Right" ? 1 : 0,
          durationMs,
          context: 0,
        });
      } catch (err) {
        toast.error(
          actionError(
            err,
            `« ${movie.title} » : ton avis n'a pas été enregistré.`,
          ),
        );
      }

      // Mise à jour profil auto
      if (newCount % AUTO_UPDATE_AFTER === 0) {
        try {
          await api.post("/api/recommendations/profile/update");
          setProfileUpdated(true);
          setTimeout(() => setProfileUpdated(false), 2500);
        } catch {
          /* silencieux */
        }
      }
    },
    [
      movies,
      activeIndex,
      swipeCount,
      loadMoreMovies,
      appendMovies,
      isTmdbFallback,
      tmdbPage,
      loadTmdbPopular,
    ],
  );

  // ── Raccourcis clavier ────────────────────────────────────────
  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      if (!currentMovie) return;
      if (e.key === "ArrowRight" || e.key === "l" || e.key === "L") {
        handleSwipe(currentMovie, "Right");
      }
      if (e.key === "ArrowLeft" || e.key === "j" || e.key === "J") {
        handleSwipe(currentMovie, "Left");
      }
    }
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [currentMovie, handleSwipe]);

  return (
    <div className="flex h-[calc(100dvh-var(--mobile-nav-h))] flex-col overflow-hidden md:h-screen">
      <TopNav />

      {/* ── Filtre disponibilité ── */}
      <div className="border-border flex flex-shrink-0 items-center justify-between border-b px-4 py-3 md:px-12">
        <div className="flex gap-2">
          {AVAILABILITY_OPTIONS.map((opt) => (
            <FilterChip
              key={opt.value}
              selected={availability === opt.value}
              size="sm"
              onClick={() => setAvailability(opt.value)}
            >
              <opt.icon className="size-4" aria-hidden="true" />{" "}
              {opt.label}{" "}
            </FilterChip>
          ))}
        </div>

        <div className="flex items-center gap-3">
          {/* Badge fallback TMDB */}
          {isTmdbFallback && (
            <span className="text-text-secondary/60 border-border rounded-pill hidden items-center gap-1.5 border px-2.5 py-1 text-xs sm:flex">
              <Globe className="size-4" aria-hidden="true" /> TMDB · Populaires
            </span>
          )}
          {/* Badge profil mis à jour */}
          {profileUpdated && (
            <span className="text-success flex animate-pulse items-center gap-1.5 text-xs">
              <CircleCheck className="size-4" aria-hidden="true" /> Profil mis à
              jour
            </span>
          )}
          {/* Compteur swipes */}
          <span className="text-text-secondary hidden text-xs sm:inline">
            {swipeCount} swipe{swipeCount !== 1 ? "s" : ""}
          </span>
        </div>
      </div>

      {/* ── Filtre plateforme ── */}
      {providers.length > 0 && (
        <div className="border-border flex flex-shrink-0 scrollbar-none gap-1.5 overflow-x-auto border-b px-4 py-2 md:px-12">
          {[
            { id: null as number | null, name: "Toutes plateformes" },
            ...providers,
          ].map((p) => (
            <FilterChip
              key={p.id ?? "all"}
              selected={providerId === p.id}
              size="sm"
              onClick={() => setProviderId(p.id)}
            >
              {p.name}{" "}
            </FilterChip>
          ))}
        </div>
      )}

      {/* ── Zone principale ── */}
      <div className="flex min-h-0 flex-1 flex-col">
        {/* Feedback like/dislike */}
        {lastAction && (
          <div
            className={cn(
              "pointer-events-none absolute inset-0 z-20 flex items-center justify-center transition-opacity duration-300",
              lastAction === "like" ? "bg-swipe-like/8" : "bg-swipe-skip/8",
            )}
          >
            {lastAction === "like" ? (
              <ThumbsUp className="size-16 opacity-80" aria-hidden="true" />
            ) : (
              <ThumbsDown className="size-16 opacity-80" aria-hidden="true" />
            )}
          </div>
        )}

        {/* Carrousel */}
        <div className="min-h-0 flex-1">
          {loading ? (
            <SwipeCardSkeleton />
          ) : error ? (
            <ErrorState
              message={error}
              onRetry={loadMovies}
              className="h-full"
            />
          ) : movies.length === 0 ? (
            <EmptyState
              icon={Layers}
              className="h-full"
              title="Plus rien à swiper ici"
              description={
                providerId
                  ? `Tu as fait le tour de ${providers.find((p) => p.id === providerId)?.name ?? "cette plateforme"} avec ce filtre, ou son catalogue n'est pas encore synchronisé.`
                  : availability === 1
                    ? "Tu as swipé tout ce qui est disponible sur ton serveur."
                    : "Aucun film ne correspond à ce filtre pour l'instant."
              }
              action={
                <>
                  {providerId && (
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => setProviderId(null)}
                    >
                      Toutes plateformes
                    </Button>
                  )}
                  {availability !== 0 && (
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => setAvailability(0)}
                    >
                      Voir tout (Mix)
                    </Button>
                  )}
                  <Button variant="ghost" size="sm" onClick={loadMovies}>
                    Réessayer
                  </Button>
                </>
              }
            />
          ) : (
            <SwipeFocusRail
              movies={movies}
              activeIndex={activeIndex}
              onSwipe={handleSwipe}
              onIndexChange={setActiveIndex}
            />
          )}
        </div>

        {/* ── Infos film central ── */}

        {/* ── Boutons Like / Dislike ── */}
        <div className="gap-fluid-swipe-actions flex flex-shrink-0 justify-center px-4 pt-3 pb-6">
          <SwipeActionButtons
            swipeState={
              lastAction === "like"
                ? "liked"
                : lastAction === "dislike"
                  ? "disliked"
                  : "idle"
            }
            onSwipe={(direction) =>
              currentMovie && handleSwipe(currentMovie, direction)
            }
            className="scale-150"
            disabled={!currentMovie || loading}
          />
        </div>
        <p className="text-text-secondary hidden pb-2 text-center text-xs md:block">
          Utilise ← / → ou J / L pour décider — clique une carte latérale pour
          naviguer
        </p>
      </div>
    </div>
  );
}
