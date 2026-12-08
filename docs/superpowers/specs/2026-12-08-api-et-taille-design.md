# Classement par API et réduction de la taille

Remplace la connexion directe à MySQL décrite dans `2026-12-08-leaderboard-railway-design.md`.

## Objectif
Réduire la taille du jeu sans en retirer de contenu.

## Conception
- **API** (`api/`, Node.js) hébergée sur Railway, service `leaderboard-api`. Elle seule se connecte à MySQL, avec le compte limité `pacman_game`, par le réseau privé.
- **Variables du service :** `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD`.
- **Routes :** `POST /scores`, `GET /scores?count=`, `GET /rank/{id}`, `GET /best`.
- **Jeu :** .NET Framework 4.8, un seul `.exe`, sans paquet NuGet ni `.pdb` en Release. L'adresse de l'API est dans `Data/ScoreRepository.cs`.
- **Schéma :** `Data/schema.sql`.

## Déploiement de l'API
```
railway up ./api --path-as-root --service leaderboard-api
```
Un merge sur GitHub ne redéploie pas l'API.

## Limites
L'API est publique et n'authentifie pas les joueurs : de faux scores restent possibles. Les envois sont limités à 20 par minute et par adresse IP.
