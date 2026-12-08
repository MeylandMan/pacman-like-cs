# Leaderboard unique sur Railway

## Intention
Tous les joueurs partagent un seul classement, hébergé sur MySQL chez Railway. Le joueur ne configure plus aucune connexion.

## Objectifs
- Le binaire ne contient aucun accès à la base en clair.
- Les accès ne sont jamais commités (le dépôt est public).
- Les paramètres du jeu ne proposent plus que le nom du joueur.

## Hors périmètre
- Empêcher un décompilateur déterminé de retrouver les accès : impossible avec une connexion directe.
- Empêcher l'envoi de faux scores.
- Migrer les scores d'une base XAMPP existante.

## Approches
| Approche | Compromis |
|---|---|
| API en ligne | Aucun mot de passe de base dans le jeu, mais un service à écrire et héberger |
| **Connexion directe à MySQL sur Railway (choisie)** | Peu de code, accès récupérables par quelqu'un de motivé |
| InfinityFree payant | Même compromis que la précédente, en payant l'hébergeur d'origine |

## Conception

**Accès.** Un fichier `db.secrets.json` à la racine, ignoré par Git, contient `host`, `port`, `user`, `password` et `database`. Un fichier `db.secrets.example.json`, commité, en montre le format.

**Brouillage.** À la compilation, une tâche MSBuild chiffre ce fichier (AES, clé aléatoire à chaque build) et génère dans `obj/` le code qui le contient. La clé est découpée en plusieurs morceaux. Le jeu déchiffre en mémoire au moment de se connecter. Sans le fichier, la compilation réussit et le classement est indiqué comme indisponible.

**Compte limité.** Le jeu n'utilise pas `root`. Un script `Data/schema.sql`, exécuté une fois sur Railway, crée la table `scores` et un utilisateur limité à `SELECT`, `INSERT` et `UPDATE` sur cette table. Même récupérés, ces accès ne permettent pas de supprimer la table ni ses lignes, mais permettent d'ajouter ou de modifier des scores.

**Code du jeu.**
- `ScoreRepository` lit les accès intégrés, impose une connexion chiffrée (TLS) et porte le délai de connexion à 10 s.
- La création de la base, de la table et la déduplication sont retirées : le compte limité n'en a pas le droit, et `schema.sql` s'en charge.
- `AppSettings` ne garde que `PlayerName`. Les anciennes clés de `settings.json` sont ignorées puis disparaissent à la sauvegarde suivante.
- `SettingsForm` perd les quatre champs MySQL et le bouton « Tester la connexion ».
- Le message d'erreur du classement ne parle plus de XAMPP : « Vérifiez votre connexion Internet. »

## Vérification
- Le projet compile avec et sans `db.secrets.json`.
- Une recherche dans les fichiers compilés (UTF-8 et UTF-16) ne trouve ni hôte, ni utilisateur, ni mot de passe.
- Un score s'enregistre et le classement s'affiche avec le compte limité sur Railway.

## Laissé au réalisateur
Le découpage exact de la clé et la forme du code généré.
