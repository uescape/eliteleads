namespace EliteLeads.Common.Utilities;

/// <summary>
/// Service for encrypting/decrypting sensitive data.
/// </summary>
public interface IEncryptionService
{
    /// <summary>
    /// Encrypts plaintext using AES-256-CBC.
    /// </summary>
    string Encrypt(string plaintext);

    /// <summary>
    /// Decrypts ciphertext using AES-256-CBC.
    /// </summary>
    string Decrypt(string ciphertext);
}
