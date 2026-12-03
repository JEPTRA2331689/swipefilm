import { api } from "@/lib/api";

// Seerr gère les demandes (approbation, quotas, envoi à Radarr/Sonarr) ;
// SwipeFilm n'a besoin que de son URL et de sa clé API admin.

export interface SeerrStatus {
  isConfigured: boolean;
  url: string | null;
}

export interface SeerrConfig {
  url: string;
  apiKeyHint: string;
  isConfigured: boolean;
}

/** Ouvert à tous les utilisateurs : sert à afficher « Demander » et le lien vers Seerr. */
export function getSeerrStatus(): Promise<SeerrStatus> {
  return api.get<SeerrStatus>("/api/seerr/status");
}

/** Admin uniquement. Null si Seerr n'est pas configuré. */
export async function getSeerrConfig(): Promise<SeerrConfig | null> {
  try {
    return await api.get<SeerrConfig>("/api/seerr");
  } catch {
    return null;
  }
}

/** Clé vide : le backend réutilise la clé déjà enregistrée. */
export function testSeerr(
  url: string,
  apiKey: string,
): Promise<{ success: boolean; version?: string; message?: string }> {
  return api.post("/api/seerr/test", { url, apiKey });
}

export function saveSeerr(
  url: string,
  apiKey: string,
): Promise<{ message: string; version?: string }> {
  return api.put("/api/seerr", { url, apiKey });
}

export async function removeSeerr(): Promise<void> {
  await api.delete("/api/seerr");
}
