"use client";

import { useCallback, useEffect, useState } from "react";
import {
  CircleCheck,
  CircleAlert,
  ExternalLink,
  Inbox,
  Plug,
} from "lucide-react";
import { cn } from "@/lib/utils";
import { Pill } from "@/components/ui/Badges";
import { friendlyError } from "@/lib/api";
import {
  SectionCard,
  CardBody,
  CardFooter,
  FieldLabel,
  FieldInput,
  BtnPrimary,
  BtnSecondary,
  BtnDanger,
  Spinner,
  type SaveState,
} from "@/shared/ui/FormPrimitives";
import {
  getSeerrConfig,
  removeSeerr,
  saveSeerr,
  testSeerr,
  type SeerrConfig,
} from "@/features/seerr/api";
import { invalidateSeerrStatus } from "@/features/seerr/useSeerrStatus";

export function SeerrSettingsSection() {
  const [config, setConfig] = useState<SeerrConfig | null>(null);
  const [loading, setLoading] = useState(true);
  const [url, setUrl] = useState("");
  const [apiKey, setApiKey] = useState("");
  const [saveState, setSaveState] = useState<SaveState>("idle");
  const [message, setMessage] = useState<string | null>(null);
  const [testing, setTesting] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    const cfg = await getSeerrConfig();
    setConfig(cfg);
    setUrl(cfg?.url ?? "");
    setApiKey("");
    setLoading(false);
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  const isConfigured = config?.isConfigured ?? false;
  // Clé vide autorisée une fois configuré : le backend garde l'actuelle.
  const canSubmit = !!url && (isConfigured || !!apiKey);

  function edit(setter: (v: string) => void) {
    return (e: React.ChangeEvent<HTMLInputElement>) => {
      setter(e.target.value);
      setSaveState("idle");
      setMessage(null);
    };
  }

  async function handleTest() {
    setTesting(true);
    setMessage(null);
    try {
      const res = await testSeerr(url, apiKey);
      setSaveState("ok");
      setMessage(res.message ?? "Connexion réussie");
    } catch (e) {
      setSaveState("error");
      setMessage(friendlyError(e, "Connexion impossible"));
    } finally {
      setTesting(false);
    }
  }

  async function handleSave() {
    setSaveState("saving");
    setMessage(null);
    try {
      await saveSeerr(url, apiKey);
      invalidateSeerrStatus();
      setSaveState("ok");
      setMessage(
        "Seerr enregistré. Les comptes et les demandes existantes sont rattachés en arrière-plan.",
      );
      await load();
    } catch (e) {
      setSaveState("error");
      setMessage(friendlyError(e, "Connexion impossible"));
    }
  }

  async function handleRemove() {
    if (
      !confirm(
        "Déconnecter Seerr ? Les utilisateurs ne pourront plus faire de demandes.",
      )
    )
      return;
    await removeSeerr();
    invalidateSeerrStatus();
    setSaveState("idle");
    setMessage(null);
    await load();
  }

  if (loading)
    return (
      <SectionCard>
        <CardBody>
          <Spinner size="md" />
        </CardBody>
      </SectionCard>
    );

  return (
    <SectionCard>
      <div className="border-border flex items-center gap-4 border-b px-6 py-5">
        <div
          className={cn(
            "flex h-10 w-10 flex-shrink-0 items-center justify-center",
            isConfigured ? "bg-accent/10" : "bg-surface-alt",
          )}
        >
          <Inbox
            className={cn(
              "size-5",
              isConfigured ? "text-accent" : "text-text-secondary",
            )}
            aria-hidden="true"
          />
        </div>
        <div className="flex-1">
          <div className="flex items-center gap-2">
            <span className="text-text-primary font-semibold">Seerr</span>
            <Pill variant={isConfigured ? "success" : "neutral"}>
              {isConfigured ? "Connecté" : "Non configuré"}
            </Pill>
          </div>
          <p className="text-text-secondary mt-0.5 text-xs">
            Approbation, quotas, qualité et Radarr/Sonarr se règlent dans Seerr.
          </p>
        </div>
        {isConfigured && config?.url && (
          <a
            href={config.url}
            target="_blank"
            rel="noreferrer"
            className="text-accent hover:text-accent/80 flex items-center gap-1 text-sm"
          >
            Ouvrir Seerr <ExternalLink className="size-4" aria-hidden="true" />
          </a>
        )}
      </div>

      <CardBody className="space-y-5">
        <div>
          <FieldLabel>URL de Seerr</FieldLabel>
          <FieldInput
            type="url"
            value={url}
            onChange={edit(setUrl)}
            placeholder="http://localhost:5055"
          />
        </div>
        <div>
          <FieldLabel>
            Clé API{" "}
            {isConfigured && config?.apiKeyHint && (
              <span className="text-text-secondary/50 font-normal">
                (actuelle : {config.apiKeyHint})
              </span>
            )}
          </FieldLabel>
          <FieldInput
            value={apiKey}
            onChange={edit(setApiKey)}
            placeholder={
              isConfigured
                ? "Laisser vide pour conserver l'actuelle"
                : "Seerr → Paramètres → Général → Clé API"
            }
            className="font-mono"
          />
        </div>

        <p className="text-text-secondary text-xs">
          Chaque demande est envoyée au nom de l&apos;utilisateur : ses droits
          et quotas Seerr s&apos;appliquent. Les comptes sont retrouvés par leur
          identifiant Jellyfin/Plex et importés dans Seerr s&apos;ils n&apos;y
          sont pas encore.
        </p>

        {message && (
          <p
            className={cn(
              "flex items-start gap-1.5 text-sm",
              saveState === "error" ? "text-error" : "text-success",
            )}
          >
            {saveState === "error" ? (
              <CircleAlert
                className="mt-0.5 size-4 flex-shrink-0"
                aria-hidden="true"
              />
            ) : (
              <CircleCheck
                className="mt-0.5 size-4 flex-shrink-0"
                aria-hidden="true"
              />
            )}
            {message}
          </p>
        )}
      </CardBody>

      <CardFooter>
        <div className="flex w-full flex-wrap items-center gap-2">
          <BtnSecondary onClick={handleTest} disabled={!canSubmit || testing}>
            {testing ? (
              <Spinner />
            ) : (
              <Plug className="size-4" aria-hidden="true" />
            )}
            Tester
          </BtnSecondary>
          <BtnPrimary
            onClick={handleSave}
            disabled={!canSubmit || saveState === "saving"}
          >
            {saveState === "saving" ? (
              <>
                <Spinner />
                Connexion…
              </>
            ) : (
              "Enregistrer"
            )}
          </BtnPrimary>
          {isConfigured && (
            <BtnDanger onClick={handleRemove} className="ml-auto">
              Déconnecter
            </BtnDanger>
          )}
        </div>
      </CardFooter>
    </SectionCard>
  );
}
