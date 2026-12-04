"use client";

import { actionError } from "@/lib/api";
import { useCallback, useEffect, useRef, useState } from "react";
import { ThumbsUp, ThumbsDown, Hourglass } from "lucide-react";
import { SwipeFocusRail } from "@/components/movie/SwipeFocusRail";
import { SwipeActionButtons } from "@/components/movie/SwipeActionButtons";
import { getSessionPool, sendSessionSwipe } from "@/features/session/api";
import { cn } from "@/lib/utils";
import { EmptyState, ErrorState } from "@/components/ui/States";
import { toast } from "@/shared/ui/Toaster";
import { friendlyError } from "@/lib/api";
import type { Movie } from "@/types";

// ✅ Recharge le pool un peu avant d'atteindre la fin de la liste plutôt
// qu'au dernier film — évite un flash "aucun film" pendant le fetch.
const RELOAD_MARGIN = 5;

export function SessionSwipeDeck({
  code,
  progressLabel,
}: {
  code: string;
  progressLabel?: string;
}) {
  const [movies, setMovies] = useState<Movie[]>([]);
  const [activeIndex, setActiveIndex] = useState(0);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [swipeCount, setSwipeCount] = useState(0);
  const [lastAction, setLastAction] = useState<"like" | "dislike" | null>(null);
  const seenIds = useRef<Set<string>>(new Set());
  const swipeStartTime = useRef<number>(Date.now());
  const loadingMoreRef = useRef(false);

  const currentMovie = movies[activeIndex] ?? null;

  const loadPool = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const { pool } = await getSessionPool(code);
      setMovies(pool);
      setActiveIndex(0);
    } catch (err) {
      setLoadError(
        friendlyError(err, "Impossible de charger les films de la session."),
      );
    } finally {
      setLoading(false);
    }
  }, [code]);

  useEffect(() => {
    loadPool();
  }, [loadPool]);

  const handleSwipe = useCallback(
    async (movie: Movie, direction: "Left" | "Right") => {
      const durationMs = Date.now() - swipeStartTime.current;
      swipeStartTime.current = Date.now();

      setLastAction(direction === "Right" ? "like" : "dislike");
      setTimeout(() => setLastAction(null), 600);

      seenIds.current.add(movie.id);

      // Rechargement lancé hors de l'updater de setState (exécutable deux fois).
      const next = activeIndex + 1;
      if (next >= movies.length - RELOAD_MARGIN && !loadingMoreRef.current) {
        loadingMoreRef.current = true;
        getSessionPool(code)
          .then(({ pool }) => {
            const fresh = pool.filter((m) => !seenIds.current.has(m.id));
            // Ajout en fin de liste, dédupliqué par id, sans toucher à l'index.
            setMovies((prev) => {
              const ids = new Set(prev.map((m) => m.id));
              return [...prev, ...fresh.filter((m) => !ids.has(m.id))];
            });
          })
          .catch((err) =>
            toast.error(
              actionError(err, "Impossible de charger plus de films."),
            ),
          )
          .finally(() => {
            loadingMoreRef.current = false;
          });
      }
      // Pas de retour au début : on reverrait un film déjà swipé.
      setActiveIndex(Math.min(next, Math.max(movies.length - 1, 0)));

      setSwipeCount((c) => c + 1);

      const payload = {
        movieId: movie.contentType === "movie" ? movie.id : undefined,
        seriesId: movie.contentType === "series" ? movie.id : undefined,
        direction,
        durationMs,
      };
      const send = (): Promise<void> =>
        sendSessionSwipe(code, payload).catch((err) => {
          // Le vote compte pour les matchs du groupe : on propose de le renvoyer.
          toast.error(
            actionError(err, `« ${movie.title} » : vote non envoyé.`),
            {
              label: "Renvoyer",
              onClick: () => void send(),
            },
          );
        });
      await send();
    },
    [movies, activeIndex, code],
  );

  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      if (!currentMovie) return;
      if (e.key === "ArrowRight" || e.key === "l" || e.key === "L")
        handleSwipe(currentMovie, "Right");
      if (e.key === "ArrowLeft" || e.key === "j" || e.key === "J")
        handleSwipe(currentMovie, "Left");
    }
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [currentMovie, handleSwipe]);

  return (
    <div className="relative flex min-h-0 flex-1 flex-col">
      <div className="border-border flex flex-shrink-0 items-center justify-between border-b px-4 py-2">
        <span className="text-text-secondary text-xs">
          {swipeCount} swipe{swipeCount !== 1 ? "s" : ""}
        </span>
        {progressLabel && (
          <span className="text-text-secondary text-xs">{progressLabel}</span>
        )}
      </div>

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

      <div className="min-h-0 flex-1">
        {loading ? (
          <div
            className="flex h-full items-center justify-center"
            aria-busy="true"
            aria-label="Chargement"
          >
            <div className="border-accent h-10 w-10 animate-spin border-2 border-t-transparent" />
          </div>
        ) : loadError ? (
          <ErrorState
            message={loadError}
            onRetry={loadPool}
            className="h-full"
          />
        ) : movies.length === 0 ? (
          <EmptyState
            icon={Hourglass}
            title="Plus rien à swiper"
            description="Tu as vu tous les films proposés pour cette session."
            className="h-full"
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
          disabled={!currentMovie || loading}
        />
      </div>
    </div>
  );
}
