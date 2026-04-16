using System.Security.Cryptography;
using System.Text;

namespace EliteLeads.Common.Utilities;

/// <summary>
/// Utility for generating and hashing API keys.
/// </summary>
public static class ApiKeyGenerator
{
    /// <summary>
    /// Generates a new random API key.
    /// Returns tuple of (fullKey, prefix, hash).
    /// Full key shown only once to user.
    /// </summary>
    public static (string FullKey, string Prefix, string Hash) GenerateNewKey()
    {
        // Generate 32 random bytes
        var keyBytes = new byte[32];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(keyBytes);
        }

        // Format: sk-<random>-<timestamp> (similar to real API keys)
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var randomPart = Convert.ToBase64String(keyBytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        var fullKey = $"sk-{randomPart}-{timestamp}";

        // Extract prefix (first 11 characters: "sk-" + 8 chars)
        var prefix = fullKey.Substring(0, Math.Min(11, fullKey.Length));

        // Compute SHA-256 hash
        var hash = ComputeHash(fullKey);

        return (fullKey, prefix, hash);
    }

    /// <summary>
    /// Verifies an API key against its hash.
    /// </summary>
    public static bool VerifyKey(string fullKey, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(fullKey) || string.IsNullOrWhiteSpace(storedHash))
            return false;

        var computedHash = ComputeHash(fullKey);
        return computedHash == storedHash;
    }

    /// <summary>
    /// Computes SHA-256 hash of the API key.
    /// </summary>
    private static string ComputeHash(string apiKey)
    {
        using (var sha256 = SHA256.Create())
        {
            var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(apiKey));
            return Convert.ToHexString(hashedBytes).ToLower();
        }
    }
}
