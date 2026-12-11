"use client";

import { TopNav } from "@/components/layout/TopNav";
import { HomeFeed } from "@/features/catalog/components/HomeFeed";

export default function HomePage() {
  return (
    <div className="min-h-screen">
      <TopNav />
      <main>
        <h1 className="sr-only">Accueil</h1>
        <HomeFeed />
      </main>
    </div>
  );
}
