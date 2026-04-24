using EliteLeads.Application.Services;
using System.Security.Cryptography;
using System.Text;

namespace EliteLeads.Tests;

/// <summary>
/// Unit tests for <see cref="WebhookSignatureService"/>.
/// No external dependencies — pure cryptography logic.
/// </summary>
public class WebhookSignatureServiceTests
{
    private readonly WebhookSignatureService _sut = new();

    // ── ComputeSignature ─────────────────────────────────────────────────────

    [Fact]
    public void ComputeSignature_WithValidSecret_ReturnsSha256Prefix()
    {
        var result = _sut.ComputeSignature("{}", "mysecret");
        Assert.StartsWith("sha256=", result);
    }

    [Fact]
    public void ComputeSignature_WithValidSecret_ReturnsLowercaseHex()
    {
        var result = _sut.ComputeSignature("{\"key\":\"value\"}", "secret");
        var hexPart = result["sha256=".Length..];
        Assert.Equal(hexPart, hexPart.ToLowerInvariant());
    }

    [Fact]
    public void ComputeSignature_WithNullSecret_ReturnsUnsignedMarker()
    {
        var result = _sut.ComputeSignature("{}", null);
        Assert.Equal("sha256=unsigned", result);
    }

    [Fact]
    public void ComputeSignature_WithEmptySecret_ReturnsUnsignedMarker()
    {
        var result = _sut.ComputeSignature("{}", string.Empty);
        Assert.Equal("sha256=unsigned", result);
    }

    [Fact]
    public void ComputeSignature_SameInputProducesSameOutput()
    {
        var payload = "{\"leadId\":42,\"event\":\"LeadAcquired\"}";
        var secret = "shared-secret";
        var first = _sut.ComputeSignature(payload, secret);
        var second = _sut.ComputeSignature(payload, secret);
        Assert.Equal(first, second);
    }

    [Fact]
    public void ComputeSignature_DifferentPayloads_ProduceDifferentSignatures()
    {
        var sig1 = _sut.ComputeSignature("{\"a\":1}", "secret");
        var sig2 = _sut.ComputeSignature("{\"a\":2}", "secret");
        Assert.NotEqual(sig1, sig2);
    }

    [Fact]
    public void ComputeSignature_DifferentSecrets_ProduceDifferentSignatures()
    {
        var sig1 = _sut.ComputeSignature("{}", "secret1");
        var sig2 = _sut.ComputeSignature("{}", "secret2");
        Assert.NotEqual(sig1, sig2);
    }

    [Fact]
    public void ComputeSignature_MatchesManualHmacSha256Calculation()
    {
        var payload = "{\"test\":true}";
        var secret = "test-secret";

        var keyBytes = Encoding.UTF8.GetBytes(secret);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        using var hmac = new HMACSHA256(keyBytes);
        var expected = "sha256=" + Convert.ToHexString(hmac.ComputeHash(payloadBytes)).ToLowerInvariant();

        var actual = _sut.ComputeSignature(payload, secret);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ComputeSignature_WithEmptyPayload_ReturnsValidSignature()
    {
        var result = _sut.ComputeSignature(string.Empty, "secret");
        Assert.StartsWith("sha256=", result);
        Assert.NotEqual("sha256=unsigned", result);
    }

    [Fact]
    public void ComputeSignature_WithUnicodePayload_ReturnsValidSignature()
    {
        var result = _sut.ComputeSignature("{\"name\":\"José García\"}", "secret");
        Assert.StartsWith("sha256=", result);
    }

    // ── VerifySignature ──────────────────────────────────────────────────────

    [Fact]
    public void VerifySignature_WithMatchingSignature_ReturnsTrue()
    {
        var payload = "{\"leadId\":1}";
        var secret = "correct-secret";
        var signature = _sut.ComputeSignature(payload, secret);

        Assert.True(_sut.VerifySignature(payload, secret, signature));
    }

    [Fact]
    public void VerifySignature_WithTamperedPayload_ReturnsFalse()
    {
        var secret = "secret";
        var originalSig = _sut.ComputeSignature("{\"leadId\":1}", secret);

        Assert.False(_sut.VerifySignature("{\"leadId\":2}", secret, originalSig));
    }

    [Fact]
    public void VerifySignature_WithWrongSecret_ReturnsFalse()
    {
        var payload = "{\"leadId\":1}";
        var signature = _sut.ComputeSignature(payload, "correct-secret");

        Assert.False(_sut.VerifySignature(payload, "wrong-secret", signature));
    }

    [Fact]
    public void VerifySignature_WithEmptyReceivedSignature_ReturnsFalse()
    {
        Assert.False(_sut.VerifySignature("{}", "secret", string.Empty));
    }

    [Fact]
    public void VerifySignature_UnsignedMarkerWithNullSecret_ReturnsTrue()
    {
        // Unsigned marker round-trip: compute with null secret, verify with null secret
        var payload = "{\"test\":1}";
        var sig = _sut.ComputeSignature(payload, null);
        Assert.True(_sut.VerifySignature(payload, null, sig));
    }

    [Fact]
    public void VerifySignature_MalformedSignatureString_ReturnsFalse()
    {
        Assert.False(_sut.VerifySignature("{}", "secret", "notasignature"));
    }

    [Fact]
    public void VerifySignature_CaseSensitiveHex_ReturnsFalse()
    {
        var payload = "{\"test\":1}";
        var secret = "sec";
        var correctSig = _sut.ComputeSignature(payload, secret);
        // Uppercase hex should not match lowercase
        var uppercaseSig = correctSig.Replace("sha256=", "sha256=").ToUpperInvariant();
        // Our service produces lowercase; if we uppercase the expected it should still compare
        // correctly because ComputeSignature always returns lowercase and FixedTimeEquals
        // does byte comparison. Uppercased string has different bytes.
        if (correctSig != uppercaseSig)
            Assert.False(_sut.VerifySignature(payload, secret, uppercaseSig));
    }
}
