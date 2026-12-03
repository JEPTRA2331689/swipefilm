"use client";

import { useEffect, useState } from "react";
import { useInView } from "react-intersection-observer";
import { SectionRow, SectionRowSkeleton } from "@/components/movie/SectionRow";
import { AutoCarousel } from "@/components/movie/HeaderCarrousel";
import { GenreCarousel } from "@/features/catalog/components/GenreCarousel";
import { PlatformCarousel } from "@/features/catalog/components/PlatformCarousel";
import { CreateSessionButton } from "@/features/session/components/CreateSessionButton";
import { useHomeSections } from "@/hooks/useHomeSections";
import { useAppStore } from "@/lib/store";
import { cn, interleave } from "@/lib/utils";
import { Film, Tv } from "lucide-react";
import { Button, ButtonLink } from "@/components/ui/Button";
import { EmptyState, ErrorState, PartialHint } from "@/components/ui/States";
import type { AvailabilityFilter, ContentTypeFilter } from "@/types";

const AVAILABILITY_FILTERS: { value: AvailabilityFilter; label: string }[] = [
  { value: 0, label: "Tous" },
  { value: 1, label: "Disponibles" },
  { value: 2, label: "À découvrir" },
];

const CONTENT_FILTERS: { value: ContentTypeFilter; label: string }[] = [
  { value: 0, label: "Films & Séries" },
  { value: 1, label: "Films" },
  { value: 2, label: "Séries" },
];

// Contenu de l'accueil. Avec providerId, toutes les sections sont limitées au
// catalogue de cette plateforme (page /platform).
export function HomeFeed({ providerId = null }: { providerId?: number | null }) {
  const user = useAppStore((s) => s.user);
  const [availability, setAvailability] = useState<AvailabilityFilter>(0);
  const [contentType, setContentType] = useState<ContentTypeFilter>(0);

  const { sections, loading, loadingMore, error, hasMore, loadMore, reload } =
    useHomeSections(!!user, availability, contentType, 20, providerId);

  const { ref, inView } = useInView({ threshold: 0, rootMargin: "400px" });

  useEffect(() => {
    if (inView && hasMore && !loadingMore) loadMore();
  }, [inView, hasMore, loadingMore, loadMore]);

  // ✅ "for_you" (films) et "for_you_series" ont le même poids (100, le plus
  // haut) donc sont toujours générées toutes les deux en page 1 — mais
  // "Récemment disponible" s'insère avant elles sans condition, donc on ne
  // peut pas se fier à sections[0]. On les cherche par id et on les
  // entrelace pour un carrousel mixte films+séries.
  const forYouMovies = sections.find((s) => s.id === "for_you")?.movies ?? [];
  const forYouSeries =
    sections.find((s) => s.id === "for_you_series")?.movies ?? [];
  const forYouMix = interleave(forYouMovies, forYouSeries);

  return (
    <>
      <div className="px-4 pt-10 pb-4 md:px-12">
        <AutoCarousel movies={forYouMix} />

        <div className="mt-5 flex flex-wrap gap-3">
          {/* Filtre disponibilité */}
          <div className="flex gap-1.5">
            {AVAILABILITY_FILTERS.map((f) => (
              <Button
                key={f.value}
                variant="secondary"
                size="sm"
                onClick={() => setAvailability(f.value)}
                className={cn(
                  "rounded-pill px-4 py-1.5 text-[13px]",
                  availability === f.value &&
                    "border-accent bg-accent/15 text-accent",
                )}
              >
                {f.label}
              </Button>
            ))}
          </div>

          <div className="bg-border hidden w-px self-stretch sm:block" />

          {/* Filtre type de contenu */}
          <div className="flex gap-1.5">
            {CONTENT_FILTERS.map((f) => (
              <Button
                key={f.value}
                variant="secondary"
                size="sm"
                onClick={() => setContentType(f.value)}
                className={cn(
                  "rounded-pill px-4 py-1.5 text-[13px]",
                  contentType === f.value &&
                    "border-secondary bg-secondary/10 text-secondary",
                )}
              >
                {f.label}
              </Button>
            ))}
          </div>

          <div className="ml-auto">
            <CreateSessionButton />
          </div>
        </div>
      </div>

      {/* Sur la page d'une plateforme, son en-tête remplace les cartes. */}
      {!providerId && <PlatformCarousel />}

      <GenreCarousel availability={availability} providerId={providerId} />

      {error && sections.length === 0 && <ErrorState message={error} onRetry={reload} />}

      {loading &&
        sections.length === 0 &&
        Array.from({ length: 4 }).map((_, i) => <SectionRowSkeleton key={i} />)}

      {sections.map((section) => (
        <SectionRow
          key={section.id}
          section={section}
          availability={availability}
          providerId={providerId}
        />
      ))}

      {!loading && !error && sections.length === 0 && !hasMore && (
        <EmptyState
          icon={providerId ? Tv : Film}
          title={providerId ? "Rien sur cette plateforme ici" : "Pas encore de recommandations"}
          description={
            providerId
              ? availability !== 0
                ? "Aucun titre de cette plateforme ne correspond à ce filtre."
                : "Son catalogue n'est peut-être pas encore synchronisé."
              : "Swipe quelques films pour que l'app apprenne tes goûts."
          }
          action={
            providerId ? (
              <ButtonLink href="/home" variant="outline" size="sm">
                Toutes plateformes
              </ButtonLink>
            ) : (
              <ButtonLink href="/swipe" variant="outline" size="sm">
                Commencer à swiper
              </ButtonLink>
            )
          }
        />
      )}

      {/* État partiel : peu de sections, on explique comment en obtenir plus. */}
      {!loading && !error && !hasMore && sections.length > 0 && sections.length < 3 && (
        <PartialHint
          action={
            <ButtonLink href="/swipe" variant="accent-soft" size="sm">
              Swiper
            </ButtonLink>
          }
        >
          Plus tu swipes, plus l&apos;accueil se remplit : chaque like ou dislike affine tes sections.
        </PartialHint>
      )}

      {loadingMore &&
        Array.from({ length: 2 }).map((_, i) => (
          <SectionRowSkeleton key={`more-${i}`} />
        ))}

      {!loading && hasMore && <div ref={ref} className="h-1" aria-hidden />}
    </>
  );
}
