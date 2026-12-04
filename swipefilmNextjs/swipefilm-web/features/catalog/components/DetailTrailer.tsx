"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { Play, Square, Volume2, VolumeX } from "lucide-react";
import { api } from "@/lib/api";
import { Button, IconButton } from "@/components/ui/Button";

// Bande-annonce des fiches film/série : démarre seule après AUTOPLAY_DELAY
// (muette, comme le carrousel d'accueil) et remplace la bannière. Le bouton
// « Bande-annonce » la lance tout de suite ou l'arrête.
const AUTOPLAY_DELAY = 10_000;

export function useDetailTrailer(kind: "movie" | "series", id?: string) {
  const [key, setKey] = useState<string | null>(null);
  const [playing, setPlaying] = useState(false);
  const [muted, setMuted] = useState(true);
  // L'utilisateur a arrêté la vidéo : on ne la relance plus automatiquement.
  const stoppedRef = useRef(false);
  const iframeRef = useRef<HTMLIFrameElement>(null);

  useEffect(() => {
    if (!id) return;
    const controller = new AbortController();
    stoppedRef.current = false;
    setKey(null);
    setPlaying(false);
    setMuted(true);
    const path =
      kind === "series"
        ? `/api/series/${id}/trailer`
        : `/api/movies/${id}/trailer`;
    api
      .get<{ youtubeKey: string | null }>(path, { signal: controller.signal })
      .then((r) => setKey(r.youtubeKey))
      .catch(() => {});
    return () => controller.abort();
  }, [kind, id]);

  useEffect(() => {
    if (!key) return;
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    const t = setTimeout(() => {
      if (!stoppedRef.current) setPlaying(true);
    }, AUTOPLAY_DELAY);
    return () => clearTimeout(t);
  }, [key]);

  const command = (func: string) =>
    iframeRef.current?.contentWindow?.postMessage(
      JSON.stringify({ event: "command", func, args: [] }),
      "*",
    );

  const toggle = useCallback(() => {
    setPlaying((p) => {
      if (p) {
        stoppedRef.current = true;
        command("stopVideo");
      }
      return !p;
    });
  }, []);

  const toggleMute = useCallback(() => {
    setMuted((m) => {
      command(m ? "unMute" : "mute");
      return !m;
    });
  }, []);

  return { key, playing, muted, toggle, toggleMute, iframeRef };
}

type Trailer = ReturnType<typeof useDetailTrailer>;

/** Vidéo par-dessus la bannière + bouton son. À placer dans le conteneur
    `relative overflow-hidden` du hero. */
export function TrailerLayer({
  trailer,
  title,
}: {
  trailer: Trailer;
  title: string;
}) {
  if (!trailer.playing || !trailer.key) return null;
  return (
    <>
      {/* Iframe surdimensionnée : pousse le titre et le logo YouTube hors
          champ (même technique que HeaderCarrousel). */}
      <div className="pointer-events-none absolute -top-[20%] left-0 h-[140%] w-full bg-black">
        <iframe
          ref={trailer.iframeRef}
          className="h-full w-full"
          src={`https://www.youtube.com/embed/${trailer.key}?autoplay=1&mute=1&controls=0&loop=1&playlist=${trailer.key}&rel=0&enablejsapi=1`}
          title={`Bande-annonce : ${title}`}
          allow="autoplay; encrypted-media"
        />
      </div>
      <IconButton
        variant="dark"
        size="md"
        onClick={trailer.toggleMute}
        aria-label={trailer.muted ? "Activer le son" : "Couper le son"}
        aria-pressed={!trailer.muted}
        className="absolute right-4 bottom-28 z-10 size-11 sm:right-8"
      >
        {trailer.muted ? (
          <VolumeX className="size-5" aria-hidden />
        ) : (
          <Volume2 className="size-5" aria-hidden />
        )}
      </IconButton>
    </>
  );
}

/** Bouton « Bande-annonce » pour la rangée d'actions de la fiche. */
export function TrailerButton({ trailer }: { trailer: Trailer }) {
  if (!trailer.key) return null;
  return (
    <Button
      variant="secondary"
      onClick={trailer.toggle}
      aria-pressed={trailer.playing}
      className="text-fluid-label gap-1.5 px-4 py-1.5"
    >
      {trailer.playing ? (
        <Square className="size-4" aria-hidden />
      ) : (
        <Play className="size-4" aria-hidden />
      )}
      {trailer.playing ? "Arrêter la bande-annonce" : "Bande-annonce"}
    </Button>
  );
}
