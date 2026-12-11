"use client";

import { useState } from "react";
import { Clapperboard } from "lucide-react";
import { friendlyError } from "@/lib/api";
import { saveTmdbKey } from "@/features/tmdb/api";
import { TmdbKeyHelp } from "@/features/tmdb/components/TmdbKeyHelp";
import {
  BtnPrimary,
  FieldInput,
  FieldLabel,
  Spinner,
} from "@/shared/ui/FormPrimitives";

// Étape obligatoire : sans TMDB, la synchronisation du serveur média ne
// trouverait ni affiche ni recommandation.
export function TmdbOnboardingStep({ onContinue }: { onContinue: () => void }) {
  const [apiKey, setApiKey] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      await saveTmdbKey(apiKey);
      onContinue();
    } catch (err) {
      setError(friendlyError(err, "Impossible de vérifier la clé."));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="mx-auto w-full max-w-md">
      <div className="mb-1 flex items-center gap-3">
        <div className="bg-accent/10 border-accent/20 flex h-9 w-9 flex-shrink-0 items-center justify-center border">
          <Clapperboard className="text-accent size-5" aria-hidden />
        </div>
        <h2 className="font-display text-text-primary text-xl font-bold">
          Connecter TMDB
        </h2>
      </div>
      <p className="text-text-secondary mb-6 ml-12 text-sm">
        TMDB fournit les affiches, les résumés et les recommandations.
      </p>

      <form onSubmit={handleSubmit} className="space-y-4">
        <div>
          <FieldLabel htmlFor="tmdb-key">Clé d&apos;API TMDB</FieldLabel>
          <FieldInput
            id="tmdb-key"
            value={apiKey}
            onChange={(e) => setApiKey(e.target.value)}
            autoComplete="off"
            spellCheck={false}
            required
            className="font-mono"
          />
        </div>
        <TmdbKeyHelp />

        {error && (
          <p role="alert" className="text-error text-sm">
            {error}
          </p>
        )}

        <BtnPrimary
          type="submit"
          className="w-full"
          disabled={submitting || !apiKey.trim()}
        >
          {submitting && <Spinner />}
          {submitting ? "Vérification…" : "Continuer"}
        </BtnPrimary>
      </form>
    </div>
  );
}
