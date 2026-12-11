import { ExternalLink } from "lucide-react";

export function TmdbKeyHelp() {
  return (
    <p className="text-text-secondary text-xs">
      La clé est gratuite : crée un compte sur TMDB, puis copie la «&nbsp;clé
      d&apos;API&nbsp;» (32 caractères) depuis{" "}
      <a
        href="https://www.themoviedb.org/settings/api"
        target="_blank"
        rel="noreferrer"
        className="text-accent inline-flex items-center gap-1 underline"
      >
        tes paramètres TMDB
        <ExternalLink className="size-3" aria-hidden />
      </a>
      .
    </p>
  );
}
