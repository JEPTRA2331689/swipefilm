# Graph Report - swipefilm  (2026-11-29)

## Corpus Check
- 260 files · ~128,318 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 11 file(s) not represented in the graph (top: (none) 6, .example 2, .ico 1)

## Summary
- 2270 nodes · 6481 edges · 102 communities (82 shown, 20 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 316 edges (avg confidence: 0.85)
- Token cost: 141,769 input · 0 output

## Community Hubs (Navigation)
- Migrations EF Core
- Paramètres & formulaires UI
- Pages accueil & navigation
- Config app Radarr/Sonarr
- Sessions de groupe (front)
- Scoring des films
- Contrôleurs setup & session
- Contrôleurs de consultation
- Permissions & requêtes API
- Moteur de reco séries
- Profils de sections
- Ma liste & cartes requête
- Configuration serveur média
- Auth & permissions front
- Profil & client API
- Imports contrôleurs ASP.NET
- Construction de l'accueil
- Login & sessions auth
- Docker Compose dev
- Modèle des requêtes
- Mise à jour des profils de goût
- Docker Compose prod
- CI/CD GitHub Actions
- Fiche série & requête
- Modèle utilisateur
- Synchro Plex & serveurs
- Serveurs média (front)
- Intégration Radarr
- Sections & cartes d'accueil
- Jobs de fond & requêtes
- Système de permissions
- Configurations EF
- Modèle session
- API recommandations
- Profil de goût séries
- Profils de lancement
- Détails TMDB
- Outillage front (dev)
- Cartes & enrichissement TMDB
- Fiche film & requête
- Assistant d'onboarding
- Intégration Sonarr
- Dépendances front
- Historique films
- Config TypeScript
- Doc & modèles (README)
- Réglages Radarr (front)
- Intégration Jellyfin
- Découverte personnalisée
- Modèle swipe
- Imports Auth
- Projet .NET & paquets
- DTO de session
- Historique séries
- Login & racine (front)
- Poids d'algorithme
- Modèle watchlist
- Carrousel d'affiches
- Config entités EF
- Script de build front
- Logs & accès Hangfire
- Matchs de session
- Cache de découverte
- Chiffrement
- Saisons de séries
- Rejoindre une session
- Rail de swipe
- Écran de synchro
- Démarrage & Hangfire
- Hub temps réel session
- DTO du setup
- Synchro historique
- Modèle Seerr
- Composant focus rail
- Fenêtre options requête
- Réglages Sonarr (front)
- Contexte de swipe
- Disponibilité films
- Disponibilité séries
- Membres de session
- DTO d'auth
- Sessions de connexion
- Saisons demandées
- Saisons disponibles
- Étape Radarr onboarding
- WeatherForecast (modèle)
- Paramètres app (BDD)
- Thème clair/sombre
- Scripts npm
- Config ESLint
- Résultat page d'accueil
- Utilisateurs serveur
- Règles agents Next.js
- Carrousel embla
- QR code
- Store zustand
- Config PostCSS
- Config Prettier
- Logos Next/Vercel
- Icône fichier
- Icône globe
- Icône fenêtre

## God Nodes (most connected - your core abstractions)
1. `AppDbContext` - 100 edges
2. `cn()` - 81 edges
3. `RecommendationEngine` - 80 edges
4. `swipefilm.Models` - 75 edges
5. `SectionProfile` - 67 edges
6. `react` - 63 edges
7. `Movie` - 58 edges
8. `User` - 58 edges
9. `UserProfile` - 57 edges
10. `Series` - 56 edges

## Surprising Connections (you probably didn't know these)
- `Movie` --conceptually_related_to--> `TMDB API`  [INFERRED]
  swipefilm/swipefilm/Models/FileName.txt → README.md
- `RefreshToken` --conceptually_related_to--> `JWT Secret Auth`  [INFERRED]
  swipefilm/swipefilm/Models/FileName.txt → README.md
- `SwipeFocusRailProps` --references--> `Movie`  [EXTRACTED]
  swipefilmNextjs/swipefilm-web/components/movie/SwipeFocusRail.tsx → swipefilmNextjs/swipefilm-web/types/index.ts
- `VerticalPosterCarouselProps` --references--> `Movie`  [EXTRACTED]
  swipefilmNextjs/swipefilm-web/components/onboarding/VerticalPosterCarousel copy.tsx → swipefilmNextjs/swipefilm-web/types/index.ts
- `VerticalPosterCarouselProps` --references--> `Movie`  [EXTRACTED]
  swipefilmNextjs/swipefilm-web/components/onboarding/VerticalPosterCarousel.tsx → swipefilmNextjs/swipefilm-web/types/index.ts

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Recommendation signals feeding UserProfile** — swipefilm_swipefilm_models_filename_swipe, swipefilm_swipefilm_models_filename_watchhistory, swipefilm_swipefilm_models_filename_userprofile, swipefilm_swipefilm_models_filename_watchlist [INFERRED 0.75]
- **Group swipe session matching** — swipefilm_swipefilm_models_filename_session, swipefilm_swipefilm_models_filename_sessionmatch, swipefilm_swipefilm_models_filename_movie, swipefilm_swipefilm_models_filename_user [EXTRACTED 1.00]
- **create-next-app default 16x16 gray (#666) icon set** — swipefilmnextjs_swipefilm_web_public_file_file_icon, swipefilmnextjs_swipefilm_web_public_globe_globe_icon, swipefilmnextjs_swipefilm_web_public_window_window_icon [INFERRED 0.85]

## Communities (102 total, 20 thin omitted)

### Community 0 - "Migrations EF Core"
Cohesion: 0.05
Nodes (23): swipefilm.Migrations, SearchController, CurrentUserId, SearchResultItemDto, AddSetupAndUserField, newRadarr, newRadarrprofile, Permission (+15 more)

### Community 1 - "Paramètres & formulaires UI"
Cohesion: 0.08
Nodes (69): lucide-react, NAV_ITEMS, SECTION_META, SectionId, SettingsPage(), SetupStepsProps, LogLevelBadge(), approveRequest() (+61 more)

### Community 2 - "Pages accueil & navigation"
Cohesion: 0.07
Nodes (57): embla-carousel-autoplay, embla-carousel-react, framer-motion, next, react-intersection-observer, AVAILABILITY_FILTERS, BrowseContent(), BrowsePage() (+49 more)

### Community 3 - "Config app Radarr/Sonarr"
Cohesion: 0.05
Nodes (21): AppConfigService, IsSetupComplete, IAppConfigService, IsSetupComplete, ArrPreferencesDto, SettingsController, SonarrController, AppConfig (+13 more)

### Community 4 - "Sessions de groupe (front)"
Cohesion: 0.07
Nodes (48): react, SessionPage(), SessionClient(), handleReveal(), AVAILABILITY_OPTIONS, SwipePage(), SwipeActionButtons(), SwipeActionButtonsProps (+40 more)

### Community 5 - "Scoring des films"
Cohesion: 0.04
Nodes (52): Movie, BackdropPath, CachedAt, CastTop5, ContentType, Directors, Genres, Id (+44 more)

### Community 6 - "Contrôleurs setup & session"
Cohesion: 0.08
Nodes (7): ArrConfigDto, BulkStatusDto, SessionController, CurrentUserId, SetupArrDto, SetupController, TmdbController

### Community 7 - "Contrôleurs de consultation"
Cohesion: 0.05
Nodes (14): JobsController, MovieController, CurrentUserId, RadarrWebhookController, SeriesController, CurrentUserId, SonarrWebhookController, SyncController (+6 more)

### Community 8 - "Permissions & requêtes API"
Cohesion: 0.09
Nodes (9): MediaRequestController, CurrentUserId, CurrentUserPermissions, PermissionsController, CurrentUserId, CurrentUserPermissions, UpdatePreferencesDto, UpdateUserDto (+1 more)

### Community 9 - "Moteur de reco séries"
Cohesion: 0.06
Nodes (29): RecommendationEngine, SwipeController, CurrentUserId, Series, BackdropPath, CachedAt, CastTop5, CreatedBy (+21 more)

### Community 10 - "Profils de sections"
Cohesion: 0.04
Nodes (45): SectionDescriptor, IsSeries, Profile, UseCache, SectionProfile, Actors, Availability, BasedOnMovieId (+37 more)

### Community 11 - "Ma liste & cartes requête"
Cohesion: 0.08
Nodes (34): class-variance-authority, FilterKey, FILTERS, ListPage(), SORT_OPTIONS, SortKey, sortMovies(), toFakeRequest() (+26 more)

### Community 12 - "Configuration serveur média"
Cohesion: 0.07
Nodes (15): AddServerDto, TestConnectionDto, JellyfinHttp, SetupServerDto, UserServerController, ServerSettings, FriendlyName, LastSyncAt (+7 more)

### Community 13 - "Auth & permissions front"
Cohesion: 0.07
Nodes (36): AppLayout(), MeResponse, ROUTE_PERMISSIONS, NavItem, metadata, RootLayout(), viewport, PermissionGuard() (+28 more)

### Community 14 - "Profil & client API"
Cohesion: 0.09
Nodes (26): COUNTRIES, CountrySelect(), LANGUAGES, ProfilePage(), handleSavePreferences(), load(), QuotaRow(), LogEntry (+18 more)

### Community 15 - "Imports contrôleurs ASP.NET"
Cohesion: 0.12
Nodes (9): swipefilm.Controllers, CreateRequestDto, DeclineRequestDto, SetDefaultsDto, SetPermissionsDto, SetPresetDto, PublicUrlDto, ChangePasswordDto (+1 more)

### Community 16 - "Construction de l'accueil"
Cohesion: 0.13
Nodes (10): ScoredMovie, AppDbContext, Movies, Series, UserProfiles, UserSeriesProfiles, AvailabilityFilter, All (+2 more)

### Community 17 - "Login & sessions auth"
Cohesion: 0.09
Nodes (4): AuthManager, SessionService, AuthController, SessionHub

### Community 18 - "Docker Compose dev"
Cohesion: 0.07
Nodes (32): depends_on, environment, healthcheck, image, ports, restart, volumes, postgres (+24 more)

### Community 19 - "Modèle des requêtes"
Cohesion: 0.06
Nodes (32): MediaRequests, MediaRequest, AvailableAt, DeclineReason, ExternalId, Id, Message, Movie (+24 more)

### Community 20 - "Mise à jour des profils de goût"
Cohesion: 0.12
Nodes (6): TasteDecay, ShortTermBuilder, Signals, SwipeDirection, Left, Right

### Community 21 - "Docker Compose prod"
Cohesion: 0.07
Nodes (31): depends_on, env_file, environment, healthcheck, image, ports, restart, volumes (+23 more)

### Community 22 - "CI/CD GitHub Actions"
Cohesion: 0.06
Nodes (31): name, permissions, runs-on, steps, env, IMAGE_NAME, REGISTRY, jobs (+23 more)

### Community 23 - "Fiche série & requête"
Cohesion: 0.11
Nodes (18): SeriesDetailPage(), DetailRow(), RatingStars(), SeasonPosterCard(), SeriesDetailClient(), SeriesRequestModal(), SeriesRequestModalProps, SeriesRequestSubmitOptions (+10 more)

### Community 24 - "Modèle utilisateur"
Cohesion: 0.07
Nodes (29): User, AutoRequestOnSwipe, AvatarUrl, CreatedAt, CreatedSessions, DiscordId, DisplayName, IsAdmin (+21 more)

### Community 25 - "Synchro Plex & serveurs"
Cohesion: 0.15
Nodes (5): IMediaServerService, MediaItem, SeasonItem, PlexService, SyncService

### Community 26 - "Serveurs média (front)"
Cohesion: 0.11
Nodes (22): AuthMode, ConnectForm(), ConnectFormProps, ServerOption, PosterBackdrop(), PosterSlider(), configureServer(), ConfigureServerPayload (+14 more)

### Community 27 - "Intégration Radarr"
Cohesion: 0.14
Nodes (3): RadarrMovieStatus, RadarrService, RadarrController

### Community 28 - "Sections & cartes d'accueil"
Cohesion: 0.10
Nodes (19): HomeSection, Id, Movies, Title, HomeSectionMovie, BackdropPath, ContentType, Genres (+11 more)

### Community 29 - "Jobs de fond & requêtes"
Cohesion: 0.15
Nodes (3): MediaRequestService, SyncBackgroundJobService, AddMovieDto

### Community 30 - "Système de permissions"
Cohesion: 0.09
Nodes (16): RequirePermissionAttribute, Permission, Admin, AutoApprove, CanRequest, CanSwipe, DefaultUser, FullAdmin (+8 more)

### Community 32 - "Modèle session"
Cohesion: 0.10
Nodes (20): Sessions, Session, Code, ContentTypeFilter, CreatedAt, CreatedBy, CreatedByUserId, ExpiresAt (+12 more)

### Community 33 - "API recommandations"
Cohesion: 0.13
Nodes (4): RecommendationController, CurrentUserId, Theme, ThemeCatalog

### Community 34 - "Profil de goût séries"
Cohesion: 0.09
Nodes (21): UserSeriesProfile, ActorCounts, ActorWeights, AvgSeasonCompletionRate, AvgSeasonsWatchedRatio, CreatorCounts, CreatorWeights, GenreCounts (+13 more)

### Community 35 - "Profils de lancement"
Cohesion: 0.10
Nodes (21): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, launchUrl, commandName (+13 more)

### Community 36 - "Détails TMDB"
Cohesion: 0.16
Nodes (7): MovieDetailDto, MovieExtraCastDto, MovieExtraDto, SeriesDetailDto, TmdbSearchItemDto, TmdbSearchResultDto, TmdbSeasonDto

### Community 37 - "Outillage front (dev)"
Cohesion: 0.13
Nodes (20): prettier, prettier-plugin-tailwindcss, tailwindcss, @tailwindcss/postcss, @types/node, @types/react, @types/react-dom, typescript (+12 more)

### Community 38 - "Cartes & enrichissement TMDB"
Cohesion: 0.14
Nodes (3): MovieCardDto, TmdbPopularItemDto, TmdbService

### Community 39 - "Fiche film & requête"
Cohesion: 0.15
Nodes (14): DetailRow(), MovieDetailClient(), handleRequest(), RatingStars(), MovieDetailPage(), handleRequest(), createRequest(), getRequestByMovie() (+6 more)

### Community 40 - "Assistant d'onboarding"
Cohesion: 0.17
Nodes (15): OnboardingPage(), handleCreateAdmin(), handlePublicUrl(), Step, STEPS, SetupBackdrop(), SetupSteps(), setupAdmin() (+7 more)

### Community 42 - "Dépendances front"
Cohesion: 0.11
Nodes (19): clsx, country-flag-icons, @microsoft/signalr, react-dom, tailwind-merge, dependencies, class-variance-authority@^0.7.1, clsx@^2.1.1 (+11 more)

### Community 43 - "Historique films"
Cohesion: 0.11
Nodes (18): WatchHistory, WatchHistoryConfiguration, WatchHistory, AbandonedAtSec, CompletionPct, ContentHash, FirstWatchedAt, Id (+10 more)

### Community 44 - "Config TypeScript"
Cohesion: 0.11
Nodes (18): compilerOptions, allowJs, esModuleInterop, incremental, isolatedModules, jsx, lib, module (+10 more)

### Community 45 - "Doc & modèles (README)"
Cohesion: 0.17
Nodes (18): Docker Compose Deployment, JWT Secret Auth, PostgreSQL, SwipeFilm, TMDB API, Movie, RefreshToken, Request (+10 more)

### Community 46 - "Réglages Radarr (front)"
Cohesion: 0.21
Nodes (11): getRadarr(), updateRadarr(), verifyRadarrWebhook(), ArrConfig, ArrPreferences, ArrProfile, ArrRootFolder, ArrStatus (+3 more)

### Community 49 - "Modèle swipe"
Cohesion: 0.12
Nodes (16): Swipes, SwipeConfiguration, Swipe, ContextMode, CreatedAt, Direction, DurationMs, Id (+8 more)

### Community 51 - "Projet .NET & paquets"
Cohesion: 0.12
Nodes (14): net8.0, DotNetEnv (3.2.0), Hangfire.AspNetCore (1.8.23), Hangfire.PostgreSql (1.21.1), Microsoft.AspNetCore.Authentication.JwtBearer (8.0.11), Microsoft.AspNetCore.Identity.EntityFrameworkCore (8.0.11), Microsoft.EntityFrameworkCore (8.0.11), Microsoft.EntityFrameworkCore.Design (8.0.11) (+6 more)

### Community 52 - "DTO de session"
Cohesion: 0.13
Nodes (9): SessionMatchResultDto, AgreePct, SessionMemberDto, SessionStateDto, SetGenreDto, HomeContentFilter, All, MoviesOnly (+1 more)

### Community 53 - "Historique séries"
Cohesion: 0.13
Nodes (15): SeriesWatchHistory, SeriesWatchHistoryConfiguration, SeriesWatchHistory, CompletionPct, ContentHash, FirstWatchedAt, Id, IsFavorite (+7 more)

### Community 54 - "Login & racine (front)"
Cohesion: 0.23
Nodes (11): LoginPage(), handleLogin(), handleMediaServer(), RootPage(), check(), checkSetupStatus(), fetchMe(), mapMeResponse() (+3 more)

### Community 55 - "Poids d'algorithme"
Cohesion: 0.13
Nodes (12): AlgoWeights, Available, Collaborative, ContentBased, History, Popularity, RecommendationContext, Discovery (+4 more)

### Community 56 - "Modèle watchlist"
Cohesion: 0.14
Nodes (13): Watchlists, WatchlistConfiguration, Watchlist, AddedAt, Id, Movie, MovieId, RemindedAt (+5 more)

### Community 57 - "Carrousel d'affiches"
Cohesion: 0.25
Nodes (11): getCenterX(), getScale(), getVisualW(), VerticalPosterCarousel(), VerticalPosterCarouselProps, getCenterX(), getScale(), getVisualW() (+3 more)

### Community 58 - "Config entités EF"
Cohesion: 0.20
Nodes (6): MovieConfiguration, MediaRequestConfiguration, SeriesConfiguration, SessionConfiguration, UserProfileConfiguration, UserSeriesProfileConfiguration

### Community 59 - "Script de build front"
Cohesion: 0.16
Nodes (9): BACKEND_WWWROOT, build(), __dirname, NEXT_BIN, onChange(), OUT_DIR, run(), WATCH_DIRS (+1 more)

### Community 60 - "Logs & accès Hangfire"
Cohesion: 0.18
Nodes (3): HangfireAuthFilter, LogsController, LogEntryDto

### Community 61 - "Matchs de session"
Cohesion: 0.17
Nodes (11): SessionMatches, SessionMatchConfiguration, SessionMatch, Id, MatchedAt, Movie, MovieId, Series (+3 more)

### Community 62 - "Cache de découverte"
Cohesion: 0.18
Nodes (10): DiscoveryCaches, DiscoveryCacheConfiguration, DiscoveryCache, Availability, ExpiresAt, GeneratedAt, Id, SectionId (+2 more)

### Community 64 - "Saisons de séries"
Cohesion: 0.20
Nodes (9): SeriesSeasons, SeriesSeasonConfiguration, SeriesSeason, EpisodeCount, Id, SeasonNumber, Series, SeriesId (+1 more)

### Community 65 - "Rejoindre une session"
Cohesion: 0.35
Nodes (8): JoinClient(), JoinPage(), joinSession(), JoinScreen(), goToSession(), handleGuestJoin(), handleJoinConnected(), handleLoginThenJoin()

### Community 66 - "Rail de swipe"
Cohesion: 0.27
Nodes (10): BASE_SPRING, posterUrl(), SwipeFocusRail(), go(), handleDragEnd(), handleKeyDown(), SwipeFocusRailProps, TAP_SPRING (+2 more)

### Community 67 - "Écran de synchro"
Cohesion: 0.31
Nodes (10): Phase, PHASE_LABEL, SyncingScreen(), run(), SyncingScreenProps, SyncStep(), getJobStatus(), waitForJob() (+2 more)

### Community 69 - "Hub temps réel session"
Cohesion: 0.22
Nodes (4): swipefilm.Hubs, JoinSessionDto, SessionSwipeDto, StartSessionDto

### Community 70 - "DTO du setup"
Cohesion: 0.20
Nodes (3): CreateAdminDto, SetupPublicUrlDto, SetupSeerrDto

### Community 72 - "Modèle Seerr"
Cohesion: 0.20
Nodes (9): UserSeerr, UserSeerr, ApiKeyEncrypted, CreatedAt, Id, IsActive, UrlEncrypted, User (+1 more)

### Community 73 - "Composant focus rail"
Cohesion: 0.24
Nodes (8): BASE_SPRING, FocusRail(), onDragEnd(), swipePower(), FocusRailItem, FocusRailProps, TAP_SPRING, wrap()

### Community 74 - "Fenêtre options requête"
Cohesion: 0.40
Nodes (8): RequestOptionsModal(), load(), RequestOptionsModalProps, load(), getRadarrQualityProfiles(), getRadarrRootFolders(), getSonarrQualityProfiles(), getSonarrRootFolders()

### Community 75 - "Réglages Sonarr (front)"
Cohesion: 0.36
Nodes (6): getSonarr(), setupSonarr(), testSonarr(), updateSonarr(), verifySonarrWebhook(), SonarrOnboardingStep()

### Community 76 - "Contexte de swipe"
Cohesion: 0.22
Nodes (7): SwipeDto, SwipeContext, Discovery, Evening, Group, Roulette, Solo

### Community 77 - "Disponibilité films"
Cohesion: 0.25
Nodes (7): ServerMovie, ServerMovieConfiguration, ServerMovie, Id, Movie, MovieId, ServerItemId

### Community 78 - "Disponibilité séries"
Cohesion: 0.25
Nodes (7): ServerSeries, ServerSeriesConfiguration, ServerSeries, Id, Series, SeriesId, ServerItemId

### Community 79 - "Membres de session"
Cohesion: 0.22
Nodes (8): SessionMembers, SessionMember, Id, JoinedAt, Session, SessionId, User, UserId

### Community 81 - "Sessions de connexion"
Cohesion: 0.25
Nodes (7): AuthSessions, AuthSession, CreatedAt, ExpiresAt, Id, User, UserId

### Community 82 - "Saisons demandées"
Cohesion: 0.29
Nodes (7): MediaRequestSeasons, MediaRequestSeasonConfiguration, MediaRequestSeason, Id, MediaRequest, MediaRequestId, SeasonNumber

### Community 83 - "Saisons disponibles"
Cohesion: 0.29
Nodes (6): ServerSeriesSeasons, ServerSeriesSeasonConfiguration, ServerSeriesSeason, Id, SeriesSeason, SeriesSeasonId

### Community 84 - "Étape Radarr onboarding"
Cohesion: 0.32
Nodes (4): setupRadarr(), testRadarr(), RadarrOnboardingStep(), ArrOnboardingStep()

### Community 85 - "WeatherForecast (modèle)"
Cohesion: 0.29
Nodes (6): swipefilm, WeatherForecast, Date, Summary, TemperatureC, TemperatureF

### Community 86 - "Paramètres app (BDD)"
Cohesion: 0.33
Nodes (5): AppSettings, AppSettingsConfiguration, AppSettings, Key, Value

### Community 87 - "Thème clair/sombre"
Cohesion: 0.48
Nodes (6): applyTheme(), getInitialTheme(), Theme, useTheme(), setTheme(), toggle()

### Community 88 - "Scripts npm"
Cohesion: 0.29
Nodes (7): scripts, build, dev, format, lint, start, watch:build

### Community 89 - "Config ESLint"
Cohesion: 0.33
Nodes (5): eslint, eslint-config-next, eslintConfig, eslint@^9, eslint-config-next@16.2.9

### Community 90 - "Résultat page d'accueil"
Cohesion: 0.40
Nodes (5): HomePageResult, HasMore, Page, PageSize, Sections

## Knowledge Gaps
- **446 isolated node(s):** `None`, `Admin`, `ManageUsers`, `CanRequest`, `AutoApprove` (+441 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 804 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **20 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `AppDbContext` connect `Construction de l'accueil` to `Migrations EF Core`, `Scoring des films`, `Contrôleurs setup & session`, `Contrôleurs de consultation`, `Permissions & requêtes API`, `Moteur de reco séries`, `Login & sessions auth`, `Modèle des requêtes`, `Mise à jour des profils de goût`, `Modèle utilisateur`, `Synchro Plex & serveurs`, `Sections & cartes d'accueil`, `Jobs de fond & requêtes`, `Configurations EF`, `Modèle session`, `API recommandations`, `Profil de goût séries`, `Cartes & enrichissement TMDB`, `Historique films`, `Découverte personnalisée`, `Modèle swipe`, `Historique séries`, `Modèle watchlist`, `Matchs de session`, `Cache de découverte`, `Saisons de séries`, `Synchro historique`, `Modèle Seerr`, `Disponibilité films`, `Disponibilité séries`, `Membres de session`, `Sessions de connexion`, `Saisons demandées`, `Saisons disponibles`, `Paramètres app (BDD)`?**
  _High betweenness centrality (0.040) - this node is a cross-community bridge._
- **What connects `None`, `Admin`, `ManageUsers` to the rest of the system?**
  _446 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Migrations EF Core` be split into smaller, more focused modules?**
  _Cohesion score 0.053620784964068545 - nodes in this community are weakly interconnected._
- **Why does `Series` connect `Moteur de reco séries` to `Migrations EF Core`, `Modèle session`, `Saisons de séries`, `Disponibilité séries`, `Découverte personnalisée`, `Construction de l'accueil`, `Modèle swipe`, `Modèle des requêtes`, `Mise à jour des profils de goût`, `Modèle watchlist`, `Synchro Plex & serveurs`, `Config entités EF`, `Sections & cartes d'accueil`, `Matchs de session`?**
  _High betweenness centrality (0.032) - this node is a cross-community bridge._
- **Should `Paramètres & formulaires UI` be split into smaller, more focused modules?**
  _Cohesion score 0.07765567765567766 - nodes in this community are weakly interconnected._
- **Why does `swipefilm.Models` connect `Configurations EF` to `Scoring des films`, `Moteur de reco séries`, `Profils de sections`, `Configuration serveur média`, `Imports contrôleurs ASP.NET`, `Construction de l'accueil`, `Modèle des requêtes`, `Système de permissions`, `Modèle session`, `API recommandations`, `Profil de goût séries`, `Imports Auth`, `DTO de session`, `Poids d'algorithme`, `Modèle watchlist`, `Matchs de session`, `Cache de découverte`, `Saisons de séries`, `Démarrage & Hangfire`, `Hub temps réel session`, `DTO du setup`, `Modèle Seerr`, `Contexte de swipe`, `Disponibilité films`, `Disponibilité séries`, `Membres de session`, `DTO d'auth`, `Sessions de connexion`, `Saisons disponibles`, `Paramètres app (BDD)`?**
  _High betweenness centrality (0.029) - this node is a cross-community bridge._
- **Should `Pages accueil & navigation` be split into smaller, more focused modules?**
  _Cohesion score 0.06693306693306693 - nodes in this community are weakly interconnected._