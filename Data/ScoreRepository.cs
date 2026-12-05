using MySqlConnector;

namespace PacmanClone.Data;

public sealed record ScoreEntry(long Id, string PlayerName, int Score);

/// <summary>Position d'un score dans le classement (1 = meilleur) sur le nombre total de scores.</summary>
public sealed record PlayerRank(int Position, int Total);

/// <summary>
/// Accès MySQL/MariaDB (XAMPP). La base et la table sont créées au besoin à chaque connexion.
/// Le classement trie par score décroissant puis par id croissant : à score égal, le plus ancien passe devant.
/// </summary>
public sealed class ScoreRepository(AppSettings settings)
{
    private const string DatabaseName = "pacman_clone";

    private const string CreateTableSql = """
        CREATE TABLE IF NOT EXISTS scores (
            id INT AUTO_INCREMENT PRIMARY KEY,
            player_name VARCHAR(16) NOT NULL,
            score INT NOT NULL,
            created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
            INDEX idx_scores_score (score)
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4
        """;

    /// <summary>Vérifie que le serveur répond et que le schéma est prêt. Lève une exception sinon.</summary>
    public async Task PingAsync()
    {
        await using var connection = await OpenAsync();
    }

    /// <summary>Enregistre un score et renvoie son id.</summary>
    public async Task<long> AddScoreAsync(string playerName, int score)
    {
        await using var connection = await OpenAsync();
        await using var command = new MySqlCommand(
            "INSERT INTO scores (player_name, score) VALUES (@name, @score)", connection);
        command.Parameters.AddWithValue("@name", AppSettings.NormalizeName(playerName));
        command.Parameters.AddWithValue("@score", score);
        await command.ExecuteNonQueryAsync();
        return command.LastInsertedId;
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
            await ExecuteAsync(connection, $"CREATE DATABASE IF NOT EXISTS `{DatabaseName}` CHARACTER SET utf8mb4");
            await connection.ChangeDatabaseAsync(DatabaseName);
            await ExecuteAsync(connection, CreateTableSql);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static async Task ExecuteAsync(MySqlConnection connection, string sql)
    {
        await using var command = new MySqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
