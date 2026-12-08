namespace PacmanClone.Data;

/// <summary>Réglages du joueur.</summary>
public sealed class AppSettings
{
    public const int MaxNameLength = 16;
    private const string DefaultName = "PLAYER";

    public string PlayerName { get; set; } = DefaultName;

    /// <summary>Nom nettoyé : sans espaces superflus, tronqué, jamais vide.</summary>
    public static string NormalizeName(string? name)
    {
        name = (name ?? "").Trim();
        if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);
        return name.Length == 0 ? DefaultName : name;
    }

    public void CopyFrom(AppSettings other)
    {
        PlayerName = NormalizeName(other.PlayerName);
    }
}
