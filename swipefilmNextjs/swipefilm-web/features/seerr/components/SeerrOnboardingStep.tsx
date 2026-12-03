"use client";

import { useState } from "react";
import { AlertTriangle, CircleCheck, Inbox, Plug } from "lucide-react";
import { cn } from "@/lib/utils";
import { friendlyError } from "@/lib/api";
import { saveSeerr, testSeerr } from "@/features/seerr/api";

// Dernière étape de l'assistant, facultative. Vit dans la carte de contenu
// partagée de app/onboarding/page.tsx (pas de carte propre).

const inputClass =
  "rounded-button border-border bg-surface text-text-primary placeholder:text-text-secondary/50 focus:border-accent/60 w-full border px-3 py-2.5 text-sm transition-colors focus:outline-none";
const labelClass =
  "text-text-secondary mb-1.5 block text-xs font-medium tracking-wider uppercase";

export function SeerrOnboardingStep({
  onContinue,
  onSkip,
}: {
  onContinue: () => void;
  onSkip: () => void;
}) {
  const [url, setUrl] = useState("");
  const [apiKey, setApiKey] = useState("");
  const [testState, setTestState] = useState<"idle" | "testing" | "ok" | "error">("idle");
  const [testMessage, setTestMessage] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const ready = !!url && !!apiKey;

  async function handleTest() {
    setTestState("testing");
    try {
      const res = await testSeerr(url, apiKey);
      setTestState("ok");
      setTestMessage(res.message ?? "Connexion réussie");
    } catch (e) {
      setTestState("error");
      setTestMessage(friendlyError(e, "Connexion impossible"));
    }
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      await saveSeerr(url, apiKey);
      onContinue();
    } catch (err) {
      setError(friendlyError(err, "Connexion impossible"));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="mx-auto w-full max-w-md">
      <div className="mb-1 flex items-center gap-3">
        <div className="bg-accent/10 border-accent/20 flex h-9 w-9 flex-shrink-0 items-center justify-center rounded-full border">
          <Inbox className="text-accent size-5" aria-hidden />
        </div>
        <h2 className="font-display text-text-primary text-xl font-bold">Connecter Seerr</h2>
      </div>
      <p className="text-text-secondary mb-6 ml-12 text-sm">
        Facultatif — pour demander des films et séries. Seerr gère l&apos;approbation,
        les quotas et l&apos;envoi à Radarr/Sonarr.
      </p>

      <form onSubmit={handleSubmit} className="space-y-4">
        <div>
          <label htmlFor="seerr-url" className={labelClass}>
            URL
          </label>
          <input
            id="seerr-url"
            type="url"
            value={url}
            onChange={(e) => {
              setUrl(e.target.value);
              setTestState("idle");
            }}
            placeholder="http://localhost:5055"
            className={inputClass}
          />
        </div>

        <div>
          <label htmlFor="seerr-key" className={labelClass}>
            Clé API
          </label>
          <input
            id="seerr-key"
            type="text"
            value={apiKey}
            onChange={(e) => {
              setApiKey(e.target.value);
              setTestState("idle");
            }}
            placeholder="Seerr → Paramètres → Général"
            className={cn(inputClass, "font-mono")}
          />
        </div>

        <button
          type="button"
          onClick={handleTest}
          disabled={!ready || testState === "testing"}
          className={cn(
            "rounded-button flex w-full items-center justify-center gap-2 border px-4 py-2.5 text-sm font-medium transition-all",
            testState === "ok"
              ? "border-success/40 bg-success/10 text-success"
              : testState === "error"
                ? "border-swipe-skip/40 bg-swipe-skip/10 text-swipe-skip"
                : "border-border bg-surface text-text-secondary hover:text-text-primary hover:border-accent/40 disabled:cursor-not-allowed disabled:opacity-40",
          )}
        >
          {testState === "testing" ? (
            <>
              <span className="h-3.5 w-3.5 animate-spin rounded-full border-2 border-current border-t-transparent" />
              Test en cours…
            </>
          ) : testState === "ok" ? (
            <>
              <CircleCheck className="size-4" aria-hidden /> {testMessage}
            </>
          ) : testState === "error" ? (
            <>
              <AlertTriangle className="size-4" aria-hidden /> {testMessage}
            </>
          ) : (
            <>
              <Plug className="size-4" aria-hidden /> Tester la connexion
            </>
          )}
        </button>

        {error && <p className="text-swipe-skip text-xs">{error}</p>}

        <button
          type="submit"
          disabled={submitting || !ready}
          className="rounded-button bg-accent hover:bg-accent/90 flex w-full items-center justify-center gap-2 px-4 py-2.5 text-sm font-medium text-white transition-all disabled:cursor-not-allowed disabled:opacity-40"
        >
          {submitting ? (
            <span className="h-3.5 w-3.5 animate-spin rounded-full border-2 border-white border-t-transparent" />
          ) : (
            "Enregistrer"
          )}
        </button>

        <button
          type="button"
          onClick={onSkip}
          className="text-text-secondary/60 hover:text-text-secondary w-full py-1 text-xs transition-colors"
        >
          Passer cette étape →
        </button>
      </form>
    </div>
  );
}
