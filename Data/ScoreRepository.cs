using MySqlConnector;

namespace PacmanClone.Data;

public sealed record ScoreEntry(long Id, string PlayerName, int Score);

/// <summary>Résultat de l'enregistrement : la ligne du joueur, son meilleur score, et s'il vient d'être battu.</summary>
public sealed record SavedScore(long Id, int BestScore, bool IsNewBest);

/// <summary>Position d'un score dans le classement (1 = meilleur) sur le nombre total de scores.</summary>
public sealed record PlayerRank(int Position, int Total);

/// <summary>
/// Accès MySQL/MariaDB (XAMPP). La base et la table sont créées au besoin à chaque connexion.
/// Un seul score par joueur (nom unique, insensible à la casse) : on conserve son meilleur.
/// Le classement trie par score décroissant puis par id croissant : à score égal, le plus ancien passe devant.
/// </summary>
public sealed class ScoreRepository(AppSettings settings, string databaseName = ScoreRepository.DefaultDatabaseName)
{
    public const string DefaultDatabaseName = "pacman_clone";

    private const string UniqueNameIndex = "uq_scores_player";

    // Bases créées avant l'unicité du nom : on ne garde que le meilleur score de chaque joueur
    // (à égalité, la ligne la plus ancienne), puis on pose la contrainte.
    private const string DeduplicateSql = """
        DELETE s FROM scores s JOIN scores o
            ON o.player_name = s.player_name AND (o.score > s.score OR (o.score = s.score AND o.id < s.id))
        """;

    private const string CreateTableSql = """
        CREATE TABLE IF NOT EXISTS scores (
            id INT AUTO_INCREMENT PRIMARY KEY,
            player_name VARCHAR(16) NOT NULL,
            score INT NOT NULL,
            created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
            UNIQUE INDEX uq_scores_player (player_name),
            INDEX idx_scores_score (score)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
        """;

    private string? _preparedFor;

    /// <summary>Vérifie que le serveur répond et que le schéma est prêt. Lève une exception sinon.</summary>
    public async Task PingAsync()
    {
        await using var connection = await OpenAsync();
    }

    /// <summary>
    /// Enregistre le score du joueur : crée sa ligne, ou met à jour son score s'il fait mieux
    /// que son meilleur précédent (un moins bon score ne l'écrase jamais).
    /// </summary>
    public async Task<SavedScore> SaveScoreAsync(string playerName, int score)
    {
        string name = AppSettings.NormalizeName(playerName);
        await using var connection = await OpenAsync();

        int? previousBest;
        await using (var select = new MySqlCommand("SELECT score FROM scores WHERE player_name = @name", connection))
        {
            select.Parameters.AddWithValue("@name", name);
            previousBest = await select.ExecuteScalarAsync() is { } value and not DBNull ? Convert.ToInt32(value) : null;
        }

        // "id = LAST_INSERT_ID(id)" rend l'id de la ligne existante lisible via LastInsertedId.
        await using var upsert = new MySqlCommand("""
            INSERT INTO scores (player_name, score) VALUES (@name, @score)
            ON DUPLICATE KEY UPDATE id = LAST_INSERT_ID(id), score = GREATEST(score, VALUES(score))
            """, connection);
        upsert.Parameters.AddWithValue("@name", name);
        upsert.Parameters.AddWithValue("@score", score);
        await upsert.ExecuteNonQueryAsync();

        int best = Math.Max(score, previousBest ?? score);
        return new SavedScore((long)upsert.LastInsertedId, best, IsNewBest: previousBest is null || score > previousBest);
    }

    public async Task<IReadOnlyList<ScoreEntry>> GetTopAsync(int count)
    {
        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT id, player_name, score FROM scores ORDER BY score DESC, id ASC LIMIT @count", connection);
        command.Parameters.AddWithValue("@count", count);

        var entries = new List<ScoreEntry>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            entries.Add(new ScoreEntry(reader.GetInt64(0), reader.GetString(1), reader.GetInt32(2)));
        return entries;
    }

    public async Task<PlayerRank> GetRankAsync(long scoreId)
    {
        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand("""
            SELECT
                (SELECT COUNT(*) FROM scores s JOIN scores me ON me.id = @id
                 WHERE s.score > me.score OR (s.score = me.score AND s.id < me.id)) + 1,
                (SELECT COUNT(*) FROM scores)
            """, connection);
        command.Parameters.AddWithValue("@id", scoreId);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return new PlayerRank(Convert.ToInt32(reader.GetValue(0)), Convert.ToInt32(reader.GetValue(1)));
    }

    public async Task<int> GetBestScoreAsync()
    {
        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand("SELECT COALESCE(MAX(score), 0) FROM scores", connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private async Task<MySqlConnection> OpenAsync()
    {
        var builder = new MySqlConnectionStringBuilder
        {
            Server = settings.DbHost,
            Port = (uint)settings.DbPort,
            UserID = settings.DbUser,
            Password = settings.DbPassword,
            ConnectionTimeout = 3,
        };

        var connection = new MySqlConnection(builder.ConnectionString);
        try
        {
            await connection.OpenAsync();

            // Le schéma n'est vérifié qu'une fois par connexion configurée ; un échec relance la vérification.
            if (_preparedFor != builder.ConnectionString)
            {
                await ExecuteAsync(connection, $"CREATE DATABASE IF NOT EXISTS `{databaseName}` CHARACTER SET utf8mb4");
                await connection.ChangeDatabaseAsync(databaseName);
                await EnsureTableAsync(connection);
                _preparedFor = builder.ConnectionString;
            }
            else
            {
                await connection.ChangeDatabaseAsync(databaseName);
            }

            return connection;
        }
        catch
        {
            _preparedFor = null;
            await connection.DisposeAsync();
            throw;
        }
    }

    private async Task EnsureTableAsync(MySqlConnection connection)
    {
        await ExecuteAsync(connection, CreateTableSql);

        await using var check = new MySqlCommand("""
            SELECT COUNT(*) FROM information_schema.statistics
            WHERE table_schema = DATABASE() AND table_name = 'scores' AND index_name = @index
            """, connection);
        check.Parameters.AddWithValue("@index", UniqueNameIndex);
        if (Convert.ToInt32(await check.ExecuteScalarAsync()) > 0) return;

        await ExecuteAsync(connection, DeduplicateSql);
        await ExecuteAsync(connection, $"ALTER TABLE scores ADD UNIQUE INDEX {UniqueNameIndex} (player_name)");
    }

    private static async Task ExecuteAsync(MySqlConnection connection, string sql)
    {
        await using var command = new MySqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
