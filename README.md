# SwipeFilm

Trouvez votre prochain film ou série, sans effort.

## Installation

### Prérequis
- [Docker](https://docs.docker.com/get-docker/) installé
- Une clé API TMDB gratuite → [themoviedb.org/settings/api](https://www.themoviedb.org/settings/api) (demandée au premier lancement)

### Démarrage rapide

```bash
curl -o docker-compose.yml https://raw.githubusercontent.com/JEPTRA2331689/swipefilm/main/docker-compose.yml
docker compose up -d
```

Ouvrir **http://localhost:8000** et suivre l'assistant.

Pour changer de port : modifier `8000` dans `docker-compose.yml`.

### Réglages facultatifs

À mettre dans un fichier `.env` à côté de `docker-compose.yml` :

| Variable | Description |
|---|---|
| `POSTGRES_PASSWORD` | Mot de passe de la base, à choisir avant le premier démarrage |
| `TMDB_API_KEY` | Clé TMDB, pour ne pas la saisir dans l'assistant |

### Données

| Volume | Contenu |
|---|---|
| `app-config` (`/config`) | Réglages, clés de session et logs |
| `postgres-data` | Base de données : comptes, swipes, catalogue |

### Mise à jour

```bash
docker compose pull
docker compose up -d
```

### Arrêter

```bash
docker compose down        # arrête (données conservées)
docker compose down -v     # arrête + supprime les données
```

---

## Support

Ouvrir une [issue GitHub](https://github.com/JEPTRA2331689/swipefilm/issues).
