"use client";

import { Suspense } from "react";
import Image from "next/image";
import { useSearchParams } from "next/navigation";
import { TopNav } from "@/components/layout/TopNav";
import { HomeFeed } from "@/features/catalog/components/HomeFeed";
import { useStreamingProviders } from "@/features/catalog/useStreamingProviders";
import Link from "next/link";
import { ArrowLeft, Tv } from "lucide-react";
import { cn, tmdbImage } from "@/lib/utils";
import { ButtonLink } from "@/components/ui/Button";
import { EmptyState } from "@/components/ui/States";

// Query string plutôt que route dynamique : l'app est un export statique.
function PlatformContent() {
  const providerId = Number(useSearchParams().get("id")) || null;
  const providers = useStreamingProviders();
  const provider = providers.find((p) => p.id === providerId);
  // Liste chargée mais id absent : lien cassé ou plateforme désactivée.
  const notFound = !providerId || (providers.length > 0 && !provider);
  const logo = provider?.logoPath ? tmdbImage(provider.logoPath, "w92") : null;

  return (
    <>
      <Link
        href="/home"
        className={cn(
          "text-text-secondary hover:text-text-primary mx-4 mt-6 inline-flex min-h-11 items-center gap-1.5 text-sm transition-colors md:mx-12",
          notFound && "hidden",
        )}
      >
        <ArrowLeft className="size-4" aria-hidden />
        Toutes les plateformes
      </Link>
      <header
        className={cn(
          "flex items-center gap-3 px-4 pt-2 md:px-12",
          notFound && "hidden",
        )}
      >
        {logo && <Image src={logo} alt="" width={40} height={40} />}
        <div>
          <h1 className="font-display text-text-primary text-2xl font-bold">
            {provider?.name ?? "Plateforme"}
          </h1>
          <p className="text-text-secondary text-xs">
            Catalogue inclus dans l&apos;abonnement · données JustWatch via TMDB
          </p>
        </div>
      </header>

      {!notFound ? (
        <HomeFeed key={providerId} providerId={providerId} />
      ) : (
        <EmptyState
          icon={Tv}
          title="Plateforme introuvable"
          description="Ce lien ne correspond à aucune plateforme suivie."
          action={
            <ButtonLink href="/home" variant="outline" size="sm">
              Retour à l&apos;accueil
            </ButtonLink>
          }
        />
      )}
    </>
  );
}

export default function PlatformPage() {
  return (
    <div className="min-h-screen">
      <TopNav />
      <main>
        <Suspense fallback={null}>
          <PlatformContent />
        </Suspense>
      </main>
    </div>
  );
}
