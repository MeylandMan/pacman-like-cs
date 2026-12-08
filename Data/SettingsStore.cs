using System.Web.Script.Serialization;

namespace PacmanClone.Data;

/// <summary>Lit et écrit les réglages dans %AppData%\PacmanClone\settings.json.</summary>
public static class SettingsStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PacmanClone", "settings.json");

    private static readonly JavaScriptSerializer Json = new();

    public static AppSettings Load()
    {
        var settings = new AppSettings();
        try
        {
            if (File.Exists(FilePath))
            {
                var saved = Json.Deserialize<AppSettings>(File.ReadAllText(FilePath));
                if (saved is not null) settings.CopyFrom(saved);
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            // Fichier illisible ou corrompu : on repart des valeurs par défaut.
        }

        return settings;
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, Json.Serialize(settings));
    }
}
