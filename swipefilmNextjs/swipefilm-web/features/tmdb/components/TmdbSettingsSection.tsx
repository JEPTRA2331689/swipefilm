"use client";

import { useEffect, useState } from "react";
import { friendlyError } from "@/lib/api";
import { toast } from "@/shared/ui/Toaster";
import {
  getTmdbConfig,
  saveTmdbKey,
  type TmdbConfig,
} from "@/features/tmdb/api";
import { TmdbKeyHelp } from "@/features/tmdb/components/TmdbKeyHelp";
import {
  BtnPrimary,
  CardBody,
  CardFooter,
  FieldInput,
  FieldLabel,
  SectionCard,
  Spinner,
} from "@/shared/ui/FormPrimitives";

export function TmdbSettingsSection() {
  const [config, setConfig] = useState<TmdbConfig | null>(null);
  const [apiKey, setApiKey] = useState("");
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getTmdbConfig()
      .then(setConfig)
      .catch((e) => setError(friendlyError(e, "Chargement impossible.")));
  }, []);

  async function handleSave(e: React.FormEvent) {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      await saveTmdbKey(apiKey);
      setApiKey("");
      toast.success("Clé TMDB enregistrée");
      setConfig(await getTmdbConfig());
    } catch (err) {
      setError(friendlyError(err, "Impossible de vérifier la clé."));
    } finally {
      setSaving(false);
    }
  }

  return (
    <SectionCard>
      <form onSubmit={handleSave}>
        <CardBody className="space-y-5">
          <div>
            <FieldLabel htmlFor="tmdb-key">
              Clé d&apos;API TMDB{" "}
              {config?.apiKeyHint && (
                <span className="font-normal">
                  (actuelle : {config.apiKeyHint})
                </span>
              )}
            </FieldLabel>
            <FieldInput
              id="tmdb-key"
              value={apiKey}
              onChange={(e) => setApiKey(e.target.value)}
              placeholder={config?.isConfigured ? "Nouvelle clé" : undefined}
              autoComplete="off"
              spellCheck={false}
              className="font-mono"
            />
          </div>
          <TmdbKeyHelp />
          {error && (
            <p role="alert" className="text-error text-sm">
              {error}
            </p>
          )}
        </CardBody>
        <CardFooter>
          <BtnPrimary type="submit" disabled={saving || !apiKey.trim()}>
            {saving && <Spinner />}
            {saving ? "Vérification…" : "Enregistrer"}
          </BtnPrimary>
        </CardFooter>
      </form>
    </SectionCard>
  );
}
