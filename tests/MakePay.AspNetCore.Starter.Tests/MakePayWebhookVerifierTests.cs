using System.Security.Cryptography;
using System.Text;
using MakePay.AspNetCore.Starter.MakePay;
using Xunit;

namespace MakePay.AspNetCore.Starter.Tests;

public sealed class MakePayWebhookVerifierTests
{
    [Fact]
    public void VerifyAcceptsValidSignature()
    {
        var body = Encoding.UTF8.GetBytes("{\"event\":{\"type\":\"payment.paid\"}}");
        var secret = "whsec_test";
        var now = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);
        var header = BuildHeader(body, secret, now);

        var isValid = MakePayWebhookVerifier.Verify(body, header, secret, now: now);

        Assert.True(isValid);
    }

    [Fact]
    public void VerifyRejectsInvalidSignature()
    {
        var body = Encoding.UTF8.GetBytes("{\"event\":{\"type\":\"payment.paid\"}}");
        var secret = "whsec_test";
        var now = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);
        var header = BuildHeader(body, secret, now);

        var isValid = MakePayWebhookVerifier.Verify(body, header, "wrong", now: now);

        Assert.False(isValid);
    }

    private static string BuildHeader(byte[] body, string secret, DateTimeOffset timestamp)
    {
        var prefix = Encoding.UTF8.GetBytes(timestamp.ToUnixTimeSeconds() + ".");
        var signedPayload = new byte[prefix.Length + body.Length];
        Buffer.BlockCopy(prefix, 0, signedPayload, 0, prefix.Length);
        Buffer.BlockCopy(body, 0, signedPayload, prefix.Length, body.Length);

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var signature = Convert.ToHexString(hmac.ComputeHash(signedPayload)).ToLowerInvariant();

        return $"t={timestamp.ToUnixTimeSeconds()},v1={signature}";
    }
}
