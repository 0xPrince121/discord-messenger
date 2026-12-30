using System.Security.Cryptography;
using System.Text;

namespace DiscordMessenger.Services;

// Stores the bot token safely using Windows DPAPI.
// DPAPI encrypts data so only the current Windows user on this PC can decrypt it.
// This is much safer than saving the token as plain text.
public static class TokenStore
{
    // ============================================================
    // OPTIONAL: BAKE THE TOKEN INTO THE EXE (PERMANENT)
    // Paste your bot token between the quotes below, then rebuild/publish the EXE.
    // Example: private const string BuiltInToken = ""; // <-- Paste bot token here only if you want to bake it into the EXE
    //
    // IMPORTANT: Anyone who gets this EXE file may be able to extract the token.
    // This is convenient, but not uncrackable. Keep the EXE private.
    // ============================================================
    private const string BuiltInToken = ""; // <-- Paste bot token here only if you want to bake it into the EXE // <-- PASTE YOUR BOT TOKEN HERE

    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DiscordMessenger");

    private static readonly string TokenPath = Path.Combine(Folder, "token.protected");

    public static bool HasBuiltInToken()
    {
        return !string.IsNullOrWhiteSpace(BuiltInToken);
    }

    public static bool TokenExists()
    {
        return HasBuiltInToken() || File.Exists(TokenPath);
    }

    public static void SaveToken(string token)
    {
        // If token is built in, do not overwrite it.
        if (HasBuiltInToken())
        {
            return;
        }

        Directory.CreateDirectory(Folder);

        byte[] plainBytes = Encoding.UTF8.GetBytes(token);
        // "null" entropy means no extra password; protection is tied to the Windows user.
        byte[] protectedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);

        File.WriteAllBytes(TokenPath, protectedBytes);
    }

    public static string? LoadToken()
    {
        // Built-in token takes priority.
        if (HasBuiltInToken())
        {
            return BuiltInToken;
        }

        if (!File.Exists(TokenPath))
        {
            return null;
        }

        try
        {
            byte[] protectedBytes = File.ReadAllBytes(TokenPath);
            byte[] plainBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            // If decryption fails (different user/PC or corrupted file), treat as no token.
            return null;
        }
    }

    public static void DeleteToken()
    {
        // Do not delete a built-in token.
        if (HasBuiltInToken())
        {
            return;
        }

        if (File.Exists(TokenPath))
        {
            File.Delete(TokenPath);
        }
    }
}


