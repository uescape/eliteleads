namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Generates and validates HMAC-SHA256 signatures for webhook payloads.
///
/// <para>
/// All outbound webhook requests include the header:
/// <c>X-Webhook-Signature: sha256=&lt;hex-encoded-hmac-sha256&gt;</c>
/// </para>
///
/// <para>
/// Recipient verification example (Python):
/// <code>
/// import hmac, hashlib
/// expected = "sha256=" + hmac.new(secret.encode(), body, hashlib.sha256).hexdigest()
/// assert hmac.compare_digest(expected, request.headers["X-Webhook-Signature"])
/// </code>
/// </para>
///
/// <para>
/// Recipient verification example (Node.js):
/// <code>
/// const sig = crypto.createHmac('sha256', secret).update(rawBody).digest('hex');
/// const expected = `sha256=${sig}`;
/// const isValid = crypto.timingSafeEqual(Buffer.from(expected), Buffer.from(received));
/// </code>
/// </para>
/// </summary>
public interface IWebhookSignatureService
{
    /// <summary>
    /// Computes the HMAC-SHA256 signature for the given JSON payload and secret.
    /// </summary>
    /// <param name="payloadJson">The raw JSON string that will be sent as the request body.</param>
    /// <param name="secret">The webhook's shared secret (stored on <see cref="EliteLeads.Domain.Entities.WebhookConfig.Secret"/>).</param>
    /// <returns>
    /// The formatted signature header value: <c>sha256=&lt;lowercase-hex&gt;</c>.
    /// Returns <c>sha256=unsigned</c> when <paramref name="secret"/> is null or empty
    /// (webhook was configured without a secret — receiver should accept without verifying).
    /// </returns>
    string ComputeSignature(string payloadJson, string? secret);

    /// <summary>
    /// Verifies that a received signature matches the payload.
    /// Uses constant-time comparison to prevent timing attacks.
    /// </summary>
    /// <param name="payloadJson">Raw request body as received.</param>
    /// <param name="secret">The webhook's shared secret.</param>
    /// <param name="receivedSignature">Value of the <c>X-Webhook-Signature</c> header.</param>
    /// <returns>True if the signature is valid; false otherwise.</returns>
    bool VerifySignature(string payloadJson, string? secret, string receivedSignature);
}
