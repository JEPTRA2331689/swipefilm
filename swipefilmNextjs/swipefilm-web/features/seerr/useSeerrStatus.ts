"use client";

import { useEffect, useState } from "react";
import { getSeerrStatus, type SeerrStatus } from "./api";

// Une seule requête par chargement de page, partagée par toutes les fiches.
let cached: Promise<SeerrStatus> | null = null;

/** Recharge l'état après une (re)configuration dans les paramètres. */
export function invalidateSeerrStatus() {
  cached = null;
}

/**
 * null pendant le chargement. En cas d'erreur, on considère Seerr configuré :
 * le bouton « Demander » reste visible et le backend renverra l'erreur exacte.
 */
export function useSeerrStatus(): SeerrStatus | null {
  const [status, setStatus] = useState<SeerrStatus | null>(null);

  useEffect(() => {
    let alive = true;
    const pending = (cached ??= getSeerrStatus().catch(() => {
      cached = null;
      return { isConfigured: true, url: null };
    }));
    pending.then((s) => alive && setStatus(s));
    return () => {
      alive = false;
    };
  }, []);

  return status;
}
