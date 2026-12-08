using System.Security.Cryptography;
using System.Text.Json;

namespace PacmanClone.Data;

public sealed record DbCredentials(string Host, uint Port, string User, string Password, string Database);

/// <summary>
/// Accès à la base, chiffrés à la compilation par Build/DbSecrets.targets à partir de db.secrets.json.
/// Cela évite qu'ils soient lisibles dans le binaire, sans les protéger d'une rétro-ingénierie.
/// </summary>
public static partial class DbSecrets
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public static DbCredentials Load()
    {
        if (Cipher.Length == 0)
            throw new InvalidOperationException("Jeu compilé sans db.secrets.json.");

        using var aes = Aes.Create();
        aes.Key = KeyA.Zip(KeyB, (a, b) => (byte)(a ^ b)).ToArray();
        using var stream = new MemoryStream(aes.DecryptCbc(Cipher, Iv));

        var credentials = JsonSerializer.Deserialize<DbCredentials>(stream, JsonOptions);
        if (credentials is not { Host.Length: > 0, Port: > 0, User.Length: > 0, Password: not null, Database.Length: > 0 })
            throw new InvalidOperationException("db.secrets.json est incomplet.");

        return credentials;
    }
}
