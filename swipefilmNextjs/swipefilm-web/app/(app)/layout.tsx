"use client";

import { useEffect } from "react";
import { usePathname, useRouter } from "next/navigation";
import { useAuth } from "@/features/auth/AuthContext";
import { Permission, hasPermission } from "@/lib/permissions";
import { MobileNav } from "@/components/layout/MobileNav";

// ✅ Repris tel quel de l'ancien middleware.ts (server) — sans PUBLIC_ROUTES
// ni le skip _next/api/favicon, devenus inutiles : ce layout ne s'exécute
// que pour des pages déjà à l'intérieur du groupe (app), jamais pour les
// routes publiques (/, /login, /onboarding) qui vivent en dehors, ni pour
// des requêtes d'assets/API.
const ROUTE_PERMISSIONS: Array<{ pattern: RegExp; permission: Permission }> = [
  { pattern: /^\/admin\/users(\/|$)/, permission: Permission.ManageUsers },
  { pattern: /^\/admin\/servers(\/|$)/, permission: Permission.Admin },
  {
    pattern: /^\/admin\/permissions(\/|$)/,
    permission: Permission.ManageUsers,
  },
  { pattern: /^\/admin(\/|$)/, permission: Permission.ViewAdminDashboard },
  { pattern: /^\/settings(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/movie(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/history(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/profile(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/search(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/watchlist(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/swipe(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/session(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/home(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/list(\/|$)/, permission: Permission.CanSwipe },
  { pattern: /^\/platform(\/|$)/, permission: Permission.CanSwipe },
];

// ✅ La session est vérifiée une seule fois par AuthProvider (au montage).
// Ce layout lit le résultat depuis le contexte : plus de fetch bloquant à
// chaque navigation, donc plus de démontage des pages.
export default function AppLayout({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const { user, loading, revalidate } = useAuth();

  const required = ROUTE_PERMISSIONS.find(({ pattern }) =>
    pattern.test(pathname),
  )?.permission;
  const authorized =
    !!user &&
    (required === undefined || hasPermission(user.permissions, required));

  // Revalidation en arrière-plan à chaque navigation (sans spinner) —
  // AuthProvider ne remet `user` à null que sur un 401.
  useEffect(() => {
    if (!loading) void revalidate();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [pathname]);

  useEffect(() => {
    if (loading) return;
    if (!user) router.replace("/login");
    else if (!authorized) router.replace("/unauthorized");
  }, [loading, user, authorized, router]);

  if (loading || !authorized) {
    return (
      <div className="flex min-h-screen items-center justify-center">
        <div className="border-accent h-8 w-8 animate-spin border-2 border-t-transparent" />
      </div>
    );
  }

  // Le swipe de groupe est plein écran : en sortir casserait la session.
  if (pathname.startsWith("/session/")) return <>{children}</>;

  return (
    <>
      {children}
      {/* Réserve la hauteur de la barre pour que le bas des pages reste visible. */}
      <div aria-hidden="true" className="h-[var(--mobile-nav-h)] md:hidden" />
      <MobileNav />
    </>
  );
}
