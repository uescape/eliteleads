using System.Security.Cryptography;
using System.Text;

namespace EliteLeads.Common.Utilities;

/// <summary>
/// Service for AES-256 encryption/decryption of sensitive data (credentials).
/// </summary>
public class EncryptionService : IEncryptionService
{
    private readonly string _encryptionKey;
    private const int KeySize = 32; // 256 bits
    private const int BlockSize = 16; // 128 bits (IV)

    public EncryptionService(string encryptionKey)
    {
        if (string.IsNullOrWhiteSpace(encryptionKey))
            throw new ArgumentException("Encryption key cannot be null or empty.", nameof(encryptionKey));

        if (encryptionKey.Length != 44) // Base64 encoded 32-byte key = 44 chars
            throw new ArgumentException("Encryption key must be 32 bytes (Base64 encoded = 44 characters).", nameof(encryptionKey));

        _encryptionKey = encryptionKey;
    }

    /// <summary>
    /// Encrypts plaintext using AES-256-CBC.
    /// </summary>
    public string Encrypt(string plaintext)
    {
        if (string.IsNullOrWhiteSpace(plaintext))
            throw new ArgumentException("Plaintext cannot be null or empty.", nameof(plaintext));

        try
        {
            var key = Convert.FromBase64String(_encryptionKey);

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.GenerateIV();

                using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream())
                {
                    // Write IV to stream (not secret, just needed for decryption)
                    ms.Write(aes.IV, 0, aes.IV.Length);

                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs))
                    {
                        sw.Write(plaintext);
                    }

                    var encrypted = ms.ToArray();
                    return Convert.ToBase64String(encrypted);
                }
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Encryption failed.", ex);
        }
    }

    /// <summary>
    /// Decrypts ciphertext using AES-256-CBC.
    /// </summary>
    public string Decrypt(string ciphertext)
    {
        if (string.IsNullOrWhiteSpace(ciphertext))
            throw new ArgumentException("Ciphertext cannot be null or empty.", nameof(ciphertext));

        try
        {
            var key = Convert.FromBase64String(_encryptionKey);
            var ciphertextBytes = Convert.FromBase64String(ciphertext);

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                // Extract IV from beginning of ciphertext
                var iv = new byte[BlockSize];
                Array.Copy(ciphertextBytes, 0, iv, 0, BlockSize);
                aes.IV = iv;

                // Encrypted data starts after IV
                var encryptedData = new byte[ciphertextBytes.Length - BlockSize];
                Array.Copy(ciphertextBytes, BlockSize, encryptedData, 0, ciphertextBytes.Length - BlockSize);

                using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream(encryptedData))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var sr = new StreamReader(cs))
                {
                    return sr.ReadToEnd();
                }
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Decryption failed.", ex);
        }
    }
}
