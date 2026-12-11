import { api } from "@/lib/api";

// TMDB fournit les affiches, résumés et recommandations : clé obligatoire.

export interface TmdbConfig {
  isConfigured: boolean;
  apiKeyHint: string | null;
}

/** Admin uniquement. */
export function getTmdbConfig(): Promise<TmdbConfig> {
  return api.get<TmdbConfig>("/api/settings/tmdb");
}

/** Le backend vérifie la clé auprès de TMDB avant de l'enregistrer. */
export async function saveTmdbKey(apiKey: string): Promise<void> {
  await api.put("/api/settings/tmdb", { apiKey });
}
