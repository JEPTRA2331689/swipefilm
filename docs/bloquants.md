# Problèmes bloquants : explication et solution

Source : revue par 15 personas (décembre 2026). Chaque point sera revérifié dans le code avant d'être corrigé.

## 1. Contenu adulte et contrôle parental
**Problème.** Le catalogue TMDB (découverte) est récupéré sans `include_adult=false` (`Auth/StreamingCatalogService.cs`, requêtes `discover`). Aucun réglage ne permet de bloquer le contenu pour adultes. Un enfant peut donc voir des affiches et bandes-annonces inadaptées dans le swipe et l'accueil.

**Solution.**
- Ajouter à l'utilisateur un booléen `BlockAdultContent` : vrai par défaut, avec une migration.
- Exposer ce réglage dans « Mon profil » (pour soi-même) et dans la gestion des utilisateurs (un admin peut l'imposer).
- Quand il est actif :
  - envoyer `include_adult=false` à TMDB ;
  - exclure les films marqués adultes des recommandations ;
  - refuser les demandes Seerr de ces films.

## 2. Swipe : écran vide toutes les ~5 cartes
**Problème.** Dans `app/(app)/swipe/page.tsx`, la pagination appelle `loadMovies()`. Cette fonction remet `loading=true`, ce qui affiche le squelette, puis remplace la liste et revient à l'index 0.

**Solution.** Créer une fonction de chargement de la page suivante, séparée de la première :
- elle utilise son propre état `loadingMore`, sans squelette ;
- elle ajoute les films à la suite avec `setMovies(prev => [...prev, ...new])`, en dédupliquant par id ;
- elle ne touche pas à `activeIndex`.

## 3. Toute l'app se démonte à chaque navigation
**Problème.** `app/(app)/layout.tsx` relance `/api/auth/me` à chaque changement de `pathname`. Pendant la vérification, il affiche un spinner à la place des pages. Résultat : l'état est perdu, tout est rechargé, et le temps d'affichage est mauvais.

**Solution.**
- Vérifier la session une seule fois, au montage.
- Ensuite, garder la page affichée pendant les revalidations en arrière-plan.
- Ne rediriger vers /login que si la session est réellement invalide (erreur 401).

## 4. Série commencée traitée comme « vue »
**Problème.** Dans `Auth/RecommendationEngine.cs` (vers la ligne 1270), le commentaire dit « toutes les saisons finies ». Pourtant, la requête exclut la série dès qu'une seule saison est vue à 90 %.

**Solution.** N'exclure une série que si toutes ses saisons connues, hors saison 0 (spéciaux), sont vues à au moins 90 %.

## 5. Sécurité
**Problèmes.**
- `POST /api/auth/register` est ouvert à tous, même après le setup.
- Le droit `ManageUsers` permet :
  - de modifier ses propres droits ;
  - d'accorder des droits que l'on n'a pas ;
  - de supprimer d'autres membres.
- `ChangePassword` ne révoque pas les autres sessions.

**Solution.**
- Register :
  - le refuser une fois le setup terminé ;
  - ou le réserver aux admins ;
  - ou le soumettre à un réglage « inscriptions ouvertes », désactivé par défaut.
- Permissions :
  - interdire de modifier ses propres droits ;
  - n'autoriser à accorder que les flags déjà détenus ;
  - réserver la suppression d'utilisateurs aux admins.
- Changement de mot de passe : supprimer les autres `AuthSessions`.

## 6. Sessions de groupe
**Problèmes.**
- Quand SignalR se reconnecte (par exemple après un verrouillage d'écran), le client ne rappelle pas `JoinGroup` : l'invité ne reçoit plus rien.
- Il n'y a ni bouton « Quitter » ni transfert d'hôte.
- Les codes de session sont générés avec `Random.Shared`, ce qui les rend prévisibles.
- `GetState` et `GetMatches` ne vérifient pas que l'appelant participe à la session.

**Solution.**
- Dans `connection.onreconnected`, rappeler `JoinGroup(code)` puis recharger l'état.
- Ajouter « Quitter » : si l'hôte part, le rôle passe au participant suivant.
- Générer les codes avec `RandomNumberGenerator`.
- Vérifier la participation sur les endpoints de lecture.
