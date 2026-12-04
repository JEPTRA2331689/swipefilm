"use client";

import { useState, useEffect, useCallback } from "react";
import { ExternalLink, Layers } from "lucide-react";
import {
  getRequests,
  cancelRequest,
  type MovieRequest,
} from "@/features/catalog/api";
import { MovieRequestCard } from "@/features/catalog/components/MovieRequestCard";
import { SectionCard, CardBody, Spinner } from "@/shared/ui/FormPrimitives";
import { useSeerrStatus } from "@/features/seerr/useSeerrStatus";
import { friendlyError } from "@/lib/api";

export function MyRequestsSection() {
  const [requests, setRequests] = useState<MovieRequest[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const seerr = useSeerrStatus();

  const load = useCallback(async () => {
    setLoading(true);
    try {
      setRequests(await getRequests());
    } catch (e) {
      setError(friendlyError(e, "Impossible de charger tes demandes."));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    load();
  }, [load]);

  async function handleCancel(id: string) {
    try {
      await cancelRequest(id);
      await load();
    } catch (e) {
      setError(friendlyError(e, "Impossible d'annuler la demande."));
    }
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
    <div className="space-y-4">
      {seerr?.url && (
        <p className="text-text-secondary flex flex-wrap items-center gap-1 text-sm">
          L&apos;approbation et le suivi détaillé se font dans
          <a
            href={seerr.url}
            target="_blank"
            rel="noreferrer"
            className="text-accent hover:text-accent/80 inline-flex items-center gap-1"
          >
            Seerr <ExternalLink className="size-3.5" aria-hidden="true" />
          </a>
        </p>
      )}
      {error && <p className="text-error text-sm">{error}</p>}
      {requests.length === 0 ? (
        <SectionCard>
          <CardBody>
            <div className="text-text-secondary flex flex-col items-center justify-center gap-3 py-8">
              <Layers className="size-8" />
              <p className="text-sm">Aucune demande pour l&apos;instant.</p>
            </div>
          </CardBody>
        </SectionCard>
      ) : (
        requests.map((req) => (
          <MovieRequestCard
            key={req.id}
            request={req}
            onCancel={handleCancel}
          />
        ))
      )}
    </div>
  );
}
