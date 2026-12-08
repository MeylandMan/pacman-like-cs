# Leaderboard Railway Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Un classement unique sur MySQL Railway, sans réglage côté joueur ni accès en clair dans le binaire.

**Architecture:** `db.secrets.json` (hors Git) est chiffré à la compilation par une tâche MSBuild qui génère une classe partielle dans `obj/`. `ScoreRepository` la déchiffre et se connecte avec un compte limité.

**Tech Stack:** .NET 9 WinForms, MySqlConnector 3.0.0, MSBuild RoslynCodeTaskFactory, Railway CLI.

**Spec:** `docs/superpowers/specs/2026-12-08-leaderboard-railway-design.md`

## Global Constraints
- Aucun accès dans Git, dans la sortie des commandes ou dans la conversation.
- Aucun commit sans accord explicite.
- Commentaires réduits au minimum.
- Compte du jeu : `SELECT`, `INSERT`, `UPDATE` sur `scores` seulement.

## Review Focus
- `db.secrets.json` absent : compilation réussie, classement « indisponible ».
- Fichier incomplet ou JSON invalide : erreur lisible, pas de plantage.
- Mot de passe avec caractères spéciaux : restitué à l'identique.
- Fichier secret modifié : le build suivant prend la nouvelle valeur.
- Ancien `settings.json` avec clés MySQL : le nom du joueur est conservé.

### Task 1: Base Railway
**Files:** Create `Data/schema.sql`, `db.secrets.json` (ignoré).
- [ ] Inspecter la base ; s'arrêter si des données existent.
- [ ] Activer le TCP Proxy si absent.
- [ ] `schema.sql` : table `scores` (même définition qu'aujourd'hui). Utilisateur `pacman_game` créé avec un mot de passe aléatoire, hors du script commité.
- [ ] Vérifier avec `SHOW GRANTS` et qu'un `DELETE` est refusé.

### Task 2: Accès chiffrés
**Files:** Create `Build/DbSecrets.targets`, `Data/DbSecrets.cs`, `db.secrets.example.json` ; Modify `PacmanClone.csproj`, `.gitignore`.
**Produces:** `DbSecrets.Load() : DbCredentials` (lève une exception si indisponible), `DbCredentials(string Host, uint Port, string User, string Password, string Database)`.
- [ ] La tâche écrit `obj/**/DbSecrets.g.cs` : texte chiffré AES, IV, clé en deux parts combinées par XOR. Tableaux vides si le fichier manque.

### Task 3: Jeu
**Files:** Modify `Data/ScoreRepository.cs`, `Data/AppSettings.cs`, `SettingsForm.cs`, `GameForm.cs`, `Screens/LeaderboardScreen.cs`.
**Produces:** `new ScoreRepository()`.
- [ ] TLS obligatoire, délai 10 s, suppression de la création de schéma et de `PingAsync`.
- [ ] Paramètres : nom seul. Message : « Vérifiez votre connexion Internet. »

### Task 4: Vérification
- [ ] `dotnet build -c Release` avec puis sans le fichier secret : 0 erreur.
- [ ] Enregistrer, lire et classer un score de test via `ScoreRepository` depuis un projet jetable du scratchpad, puis le supprimer avec `root`.
- [ ] Chercher hôte, utilisateur, mot de passe en UTF-8 et UTF-16 dans `bin/` et `obj/` : aucune occurrence.
