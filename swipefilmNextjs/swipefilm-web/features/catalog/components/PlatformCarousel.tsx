"use client";

import Image from "next/image";
import Link from "next/link";
import { ScrollArrows } from "@/components/ui/ScrollArrows";
import { useHorizontalScroll } from "@/hooks/useHorizontalScroll";
import { tmdbImage } from "@/lib/utils";
import { useStreamingProviders } from "../useStreamingProviders";

const countFormat = new Intl.NumberFormat("fr-FR");

// Même gabarit que « Parcourir par genre » : fond = titre le plus populaire du
// catalogue (résolu côté backend), logo + nom + nombre de titres. Clic → page
// de la plateforme, qui reprend les sections de l'accueil limitées à son catalogue.
export function PlatformCarousel() {
  const providers = useStreamingProviders();
  const { containerRef, canScrollLeft, canScrollRight, scrollByPage } =
    useHorizontalScroll<HTMLDivElement>();

  if (providers.length === 0) return null;

  return (
    <section aria-labelledby="platforms-title" className="border-border border-t pt-5 pb-2 sm:pt-7">
      <div className="mb-3 flex items-baseline justify-between gap-2 px-3 sm:gap-3 sm:px-6 md:px-12">
        <div className="flex items-center gap-3">
          <div className="bg-accent h-5 w-0.5 rounded-full opacity-70" />
          <h2
            id="platforms-title"
            className="font-display text-text-primary text-base sm:text-[17px] lg:text-[19px]"
          >
            Parcourir par plateforme
          </h2>
        </div>
        <ScrollArrows
          canScrollLeft={canScrollLeft}
          canScrollRight={canScrollRight}
          onScrollLeft={() => scrollByPage("left")}
          onScrollRight={() => scrollByPage("right")}
        />
      </div>

      <div className="relative">
        <div className="from-bg-primary pointer-events-none absolute top-0 bottom-0 left-0 z-10 w-8 bg-gradient-to-r to-transparent sm:w-12 md:w-16" />
        <div className="from-bg-primary pointer-events-none absolute top-0 right-0 bottom-0 z-10 w-8 bg-gradient-to-l to-transparent sm:w-12 md:w-16" />

        <div
          ref={containerRef}
          className="scrollbar-hide flex snap-x snap-proximity gap-2.5 overflow-x-auto scroll-smooth px-3 pb-3 sm:gap-3 sm:px-6 md:gap-3.5 md:px-12"
        >
          {providers.map((p) => {
            const backdrop = tmdbImage(p.backdropPath, "w500");
            const logo = tmdbImage(p.logoPath, "w92");
            return (
              <Link
                key={p.id}
                href={`/platform?id=${p.id}`}
                className="group focus-visible:ring-accent relative aspect-video w-[280px] flex-shrink-0 snap-start overflow-hidden rounded-lg focus-visible:ring-2 focus-visible:outline-none sm:w-[400px]"
              >
                <div className="bg-surface-alt absolute inset-0">
                  {backdrop && (
                    <Image
                      src={backdrop}
                      alt=""
                      fill
                      sizes="(min-width: 640px) 400px, 280px"
                      className="object-cover transition-transform duration-300 group-hover:scale-105"
                      aria-hidden
                    />
                  )}
                </div>
                <div className="absolute inset-0 bg-black/55 transition-colors group-hover:bg-black/45" />
                <div className="absolute inset-0 flex flex-col items-center justify-center gap-2 p-3 sm:gap-3">
                  {logo && (
                    <Image
                      src={logo}
                      alt=""
                      width={56}
                      height={56}
                      className="size-11 rounded-xl shadow-lg sm:size-14"
                      aria-hidden
                    />
                  )}
                  <span className="font-display text-text-primary-inside-poster text-center text-2xl drop-shadow sm:text-3xl">
                    {p.name}
                  </span>
                  <span className="text-text-primary-inside-poster/80 text-xs drop-shadow">
                    {countFormat.format(p.titleCount)} titres
                  </span>
                </div>
              </Link>
            );
          })}
        </div>
      </div>
    </section>
  );
}
