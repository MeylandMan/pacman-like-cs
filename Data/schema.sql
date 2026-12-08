-- À exécuter une fois avec un compte administrateur, sur la base du classement.
CREATE TABLE IF NOT EXISTS scores (
    id INT AUTO_INCREMENT PRIMARY KEY,
    player_name VARCHAR(16) NOT NULL,
    score INT NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE INDEX uq_scores_player (player_name),
    INDEX idx_scores_score (score)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Compte utilisé par le jeu (choisir un mot de passe aléatoire) :
-- CREATE USER 'pacman_game'@'%' IDENTIFIED BY '...' REQUIRE SSL;
-- GRANT SELECT, INSERT, UPDATE ON scores TO 'pacman_game'@'%';
