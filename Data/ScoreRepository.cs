using System.Net.Http;
using System.Text;
using System.Web.Script.Serialization;

namespace PacmanClone.Data;

public sealed record ScoreEntry(long Id, string PlayerName, int Score);

/// <summary>Résultat de l'enregistrement : la ligne du joueur, son meilleur score, et s'il vient d'être battu.</summary>
public sealed record SavedScore(long Id, int BestScore, bool IsNewBest);

/// <summary>Position d'un score dans le classement (1 = meilleur) sur le nombre total de scores.</summary>
public sealed record PlayerRank(int Position, int Total);

/// <summary>
/// Accès au classement partagé par l'API HTTP (dossier api/), seule à connaître la base.
/// Un seul score par joueur (nom unique, insensible à la casse) : on conserve son meilleur.
/// Le classement trie par score décroissant puis par id croissant : à score égal, le plus ancien passe devant.
/// </summary>
public sealed class ScoreRepository
{
    private const string ApiUrl = "https://leaderboard-api-production-e3fcdc7a.up.railway.app";

    private static readonly HttpClient Http = new() { BaseAddress = new Uri(ApiUrl), Timeout = TimeSpan.FromSeconds(10) };
    private static readonly JavaScriptSerializer Json = new();

    /// <summary>
    /// Enregistre le score du joueur : crée sa ligne, ou met à jour son score s'il fait mieux
    /// que son meilleur précédent (un moins bon score ne l'écrase jamais).
    /// </summary>
    public async Task<SavedScore> SaveScoreAsync(string playerName, int score)
    {
        var body = Json.Serialize(new { name = AppSettings.NormalizeName(playerName), score });
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await Http.PostAsync("/scores", content);
        var saved = Object(await ReadAsync(response));
        return new SavedScore(Convert.ToInt64(saved["id"]), Convert.ToInt32(saved["bestScore"]), Convert.ToBoolean(saved["isNewBest"]));
    }

    public async Task<IReadOnlyList<ScoreEntry>> GetTopAsync(int count) =>
        ((object[])await GetAsync($"/scores?count={count}"))
            .Select(Object)
            .Select(e => new ScoreEntry(Convert.ToInt64(e["id"]), (string)e["playerName"], Convert.ToInt32(e["score"])))
            .ToList();

    public async Task<PlayerRank> GetRankAsync(long scoreId)
    {
        var rank = Object(await GetAsync($"/rank/{scoreId}"));
        return new PlayerRank(Convert.ToInt32(rank["position"]), Convert.ToInt32(rank["total"]));
    }

    public async Task<int> GetBestScoreAsync() => Convert.ToInt32(Object(await GetAsync("/best"))["best"]);

    private static async Task<object> GetAsync(string path)
    {
        using var response = await Http.GetAsync(path);
        return await ReadAsync(response);
    }

    private static async Task<object> ReadAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return Json.DeserializeObject(await response.Content.ReadAsStringAsync());
    }

    private static Dictionary<string, object> Object(object value) => (Dictionary<string, object>)value;
}
