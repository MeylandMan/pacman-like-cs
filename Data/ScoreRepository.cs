using MySqlConnector;

namespace PacmanClone.Data;

public sealed record ScoreEntry(long Id, string PlayerName, int Score);

/// <summary>Résultat de l'enregistrement : la ligne du joueur, son meilleur score, et s'il vient d'être battu.</summary>
public sealed record SavedScore(long Id, int BestScore, bool IsNewBest);

/// <summary>Position d'un score dans le classement (1 = meilleur) sur le nombre total de scores.</summary>
public sealed record PlayerRank(int Position, int Total);

/// <summary>
/// Accès à la base MySQL partagée. Le schéma est créé à part (Data/schema.sql).
/// Un seul score par joueur (nom unique, insensible à la casse) : on conserve son meilleur.
/// Le classement trie par score décroissant puis par id croissant : à score égal, le plus ancien passe devant.
/// </summary>
public sealed class ScoreRepository
{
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

    private static async Task<MySqlConnection> OpenAsync()
    {
        var credentials = DbSecrets.Load();
        var builder = new MySqlConnectionStringBuilder
        {
            Server = credentials.Host,
            Port = credentials.Port,
            UserID = credentials.User,
            Password = credentials.Password,
            Database = credentials.Database,
            SslMode = MySqlSslMode.Required,
            ConnectionTimeout = 10,
        };

        var connection = new MySqlConnection(builder.ConnectionString);
        try
        {
            await connection.OpenAsync();
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
