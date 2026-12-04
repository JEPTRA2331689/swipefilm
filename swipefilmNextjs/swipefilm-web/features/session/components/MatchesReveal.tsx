"use client";

import { useState } from "react";
import { Users, PlayCircle } from "lucide-react";
import { createRequest } from "@/features/catalog/api";
import { useSeerrStatus } from "@/features/seerr/useSeerrStatus";
import { friendlyError } from "@/lib/api";
import { ButtonLink } from "@/components/ui/Button";
import { tmdbImage } from "@/lib/utils";
import type { SessionMatchResult } from "@/features/session/api";

export function MatchesReveal({ matches }: { matches: SessionMatchResult[] }) {
  const seerr = useSeerrStatus();
  const [submitting, setSubmitting] = useState<string | null>(null);
  const [requested, setRequested] = useState<Set<string>>(new Set());
  const [error, setError] = useState<string | null>(null);

  // Envoi direct à Seerr (qualité et dossier : ses réglages par défaut).
  async function handleRequest(m: SessionMatchResult, key: string) {
    setSubmitting(key);
    setError(null);
    try {
      await createRequest({
        movieId: m.movieId ?? undefined,
        seriesId: m.seriesId ?? undefined,
      });
      setRequested((prev) => new Set(prev).add(key));
    } catch (err) {
      setError(`${m.title} : ${friendlyError(err, "la demande a échoué.")}`);
    } finally {
      setSubmitting(null);
    }
  }

  if (matches.length === 0) {
    return (
      <div className="text-text-secondary flex flex-1 flex-col items-center justify-center gap-2 py-16 text-center text-sm">
        <Users className="size-8 opacity-40" aria-hidden />
        Personne n&apos;a trouvé de consensus cette fois — réessayez avec un
        autre genre !
      </div>
    );
  }

  return (
    <div className="mx-auto w-full max-w-4xl px-4 py-8">
      <h2 className="font-display text-text-primary mb-1 text-xl font-semibold">
        Les résultats du groupe
      </h2>
      <p className="text-text-secondary mb-6 text-sm">
        Classés par consensus — le pourcentage du groupe qui a aimé.
      </p>
      {error && (
        <p role="alert" className="text-swipe-skip mb-4 text-sm">
          {error}
        </p>
      )}

      <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 md:grid-cols-4">
        {matches.map((m) => {
          const key = m.movieId ?? m.seriesId ?? m.title;
          const poster = tmdbImage(m.posterPath, "w342");
          return (
            <div key={key} className="flex flex-col gap-2">
              <div className="bg-surface-alt relative aspect-[2/3] overflow-hidden">
                {poster ? (
                  // eslint-disable-next-line @next/next/no-img-element
                  <img
                    src={poster}
                    alt={m.title}
                    className="h-full w-full object-cover"
                  />
                ) : (
                  <div className="text-text-secondary flex h-full items-center justify-center p-2 text-center text-xs">
                    {m.title}
                  </div>
                )}
                <div className="absolute top-2 right-2 bg-black/70 px-2 py-0.5 text-xs font-semibold text-white">
                  {Math.round(m.agreePct * 100)}%
                </div>
              </div>
              <p className="text-text-primary line-clamp-1 text-sm font-medium">
                {m.title}
              </p>
              <p className="text-text-secondary text-xs">
                {m.agreeCount}/{m.memberCount} ont aimé
              </p>
              {/* ✅ Même schéma que la fiche film/série (MovieDetailClient) :
              déjà dispo → lien direct Jellyfin/Plex, sinon Demander. */}
              {m.isAvailable && (m.jellyfinUrl || m.plexUrl) ? (
                <ButtonLink
                  variant="secondary"
                  href={(m.jellyfinUrl ?? m.plexUrl)!}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="border-swipe-star/40 bg-swipe-star/10 text-swipe-star hover:bg-swipe-star/20 gap-1.5 border px-2 py-1.5 text-xs font-medium"
                >
                  <PlayCircle className="size-3.5" aria-hidden />
                  {m.jellyfinUrl ? "Ouvrir dans Jellyfin" : "Ouvrir dans Plex"}
                </ButtonLink>
              ) : seerr?.isConfigured ? (
                <button
                  type="button"
                  onClick={() => handleRequest(m, key)}
                  disabled={requested.has(key) || submitting === key}
                  className="border-accent/40 bg-accent/10 text-accent hover:bg-accent/20 border px-2 py-1.5 text-xs font-medium disabled:opacity-40"
                >
                  {requested.has(key)
                    ? "Demandé ✓"
                    : submitting === key
                      ? "Envoi…"
                      : "Demander"}
                </button>
              ) : null}
            </div>
          );
        })}
      </div>
    </div>
  );
}
