"use client";

import { useEffect, useState } from "react";
import { getStreamingProviders, type StreamingProviderInfo } from "./api";

// Liste partagée entre l'accueil, la page plateforme et Swipe : chargée une fois.
let cache: Promise<StreamingProviderInfo[]> | null = null;

export function useStreamingProviders() {
  const [providers, setProviders] = useState<StreamingProviderInfo[]>([]);

  useEffect(() => {
    cache ??= getStreamingProviders().catch(() => {
      cache = null;
      return [];
    });
    let active = true;
    cache.then((list) => {
      if (active) setProviders(list.filter((p) => p.titleCount > 0));
    });
    return () => {
      active = false;
    };
  }, []);

  return providers;
}
