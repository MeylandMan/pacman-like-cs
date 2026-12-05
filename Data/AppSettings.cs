namespace PacmanClone.Data;

/// <summary>Réglages du joueur et de la connexion MySQL (valeurs par défaut de XAMPP).</summary>
public sealed class AppSettings
{
    public const int MaxNameLength = 16;
    private const string DefaultName = "PLAYER";

    public string PlayerName { get; set; } = DefaultName;
    public string DbHost { get; set; } = "127.0.0.1";
    public int DbPort { get; set; } = 3306;
    public string DbUser { get; set; } = "root";
    public string DbPassword { get; set; } = "";

    /// <summary>Nom nettoyé : sans espaces superflus, tronqué, jamais vide.</summary>
    public static string NormalizeName(string? name)
    {
        name = (name ?? "").Trim();
        if (name.Length > MaxNameLength) name = name[..MaxNameLength];
        return name.Length == 0 ? DefaultName : name;
    }

    public void CopyFrom(AppSettings other)
    {
        PlayerName = NormalizeName(other.PlayerName);
        DbHost = other.DbHost;
        DbPort = other.DbPort;
        DbUser = other.DbUser;
        DbPassword = other.DbPassword;
    }
}
