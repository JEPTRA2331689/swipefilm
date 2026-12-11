"use client";

import { useId, useState } from "react";
import { CircleCheck } from "lucide-react";
import { changePassword } from "@/features/profile/api";
import {
  SectionCard,
  CardBody,
  CardFooter,
  FieldLabel,
  FieldPassword,
  BtnPrimary,
  Spinner,
} from "@/shared/ui/FormPrimitives";

export function MyPasswordSection() {
  const id = useId();
  const [current, setCurrent] = useState("");
  const [next, setNext] = useState("");
  const [confirm, setConfirm] = useState("");
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleSave(e: React.FormEvent) {
    e.preventDefault();
    if (next !== confirm) {
      setError("Les mots de passe ne correspondent pas.");
      return;
    }
    setSaving(true);
    setError(null);
    try {
      await changePassword(current, next);
      setCurrent("");
      setNext("");
      setConfirm("");
      setSaved(true);
      setTimeout(() => setSaved(false), 2000);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Erreur");
    } finally {
      setSaving(false);
    }
  }

  return (
    <SectionCard>
      <form onSubmit={handleSave}>
        <CardBody className="space-y-5">
          <div>
            <FieldLabel htmlFor={`${id}-current`}>
              Mot de passe actuel
            </FieldLabel>
            <FieldPassword
              id={`${id}-current`}
              autoComplete="current-password"
              value={current}
              onChange={(e) => setCurrent(e.target.value)}
              required
            />
          </div>
          <div className="grid grid-cols-1 gap-5 sm:grid-cols-2">
            <div>
              <FieldLabel htmlFor={`${id}-next`}>
                Nouveau mot de passe
              </FieldLabel>
              <FieldPassword
                id={`${id}-next`}
                autoComplete="new-password"
                value={next}
                onChange={(e) => setNext(e.target.value)}
                required
              />
            </div>
            <div>
              <FieldLabel htmlFor={`${id}-confirm`}>
                Confirmer le mot de passe
              </FieldLabel>
              <FieldPassword
                id={`${id}-confirm`}
                autoComplete="new-password"
                value={confirm}
                onChange={(e) => setConfirm(e.target.value)}
                required
              />
            </div>
          </div>
          {error && (
            <p role="alert" className="text-error text-sm">
              {error}
            </p>
          )}
        </CardBody>
        <CardFooter>
          {saved && (
            <span
              role="status"
              className="text-success mr-auto flex items-center gap-1.5 text-sm"
            >
              <CircleCheck className="size-4" /> Modifié
            </span>
          )}
          <BtnPrimary type="submit" disabled={saving}>
            {saving && <Spinner />}
            Modifier le mot de passe
          </BtnPrimary>
        </CardFooter>
      </form>
    </SectionCard>
  );
}
