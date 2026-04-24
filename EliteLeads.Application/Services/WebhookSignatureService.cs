using EliteLeads.Application.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace EliteLeads.Application.Services;

/// <summary>
/// Generates and verifies HMAC-SHA256 signatures for webhook payloads.
///
/// <para>Signature format: <c>sha256=&lt;lowercase-hex-digest&gt;</c></para>
///
/// <para>
/// When a webhook is configured without a secret, the signature header value
/// will be <c>sha256=unsigned</c>. Recipients should either skip verification
/// or reject the request depending on their security requirements.
/// </para>
/// </summary>
public class WebhookSignatureService : IWebhookSignatureService
{
    private const string UnsignedMarker = "sha256=unsigned";

    /// <inheritdoc />
    public string ComputeSignature(string payloadJson, string? secret)
    {
        if (string.IsNullOrEmpty(secret))
            return UnsignedMarker;

        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var payloadBytes = Encoding.UTF8.GetBytes(payloadJson);

        using var hmac = new HMACSHA256(keyBytes);
        var hashBytes = hmac.ComputeHash(payloadBytes);
        return "sha256=" + Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    /// <inheritdoc />
    public bool VerifySignature(string payloadJson, string? secret, string receivedSignature)
    {
        if (string.IsNullOrEmpty(receivedSignature))
            return false;

        var expected = ComputeSignature(payloadJson, secret);

        // Constant-time comparison prevents timing attacks
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(receivedSignature));
    }
}
