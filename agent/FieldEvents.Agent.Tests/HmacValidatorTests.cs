using System.Security.Cryptography;
using System.Text;
using FieldEvents.Agent.Reception;
using Xunit;

namespace FieldEvents.Agent.Tests;

public class HmacValidatorTests
{
    private const string SourceId = "monitoring";
    private const string Secret = "test-secret";
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly byte[] Body = Encoding.UTF8.GetBytes("""{"externalId":"A-1","title":"T"}""");

    private readonly HmacValidator _validator = new(new Dictionary<string, string> { [SourceId] = Secret });

    private static string Sign(string timestamp, byte[] body, string secret = Secret)
    {
        var message = Encoding.UTF8.GetBytes(timestamp + ".").Concat(body).ToArray();
        return Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), message)).ToLowerInvariant();
    }

    [Fact]
    public void Valid_signature_is_accepted()
    {
        var ts = Now.ToUnixTimeSeconds().ToString();

        Assert.True(_validator.IsValid(SourceId, ts, Sign(ts, Body), Body, Now));
    }

    [Fact]
    public void Modified_body_is_rejected()
    {
        var ts = Now.ToUnixTimeSeconds().ToString();
        var signature = Sign(ts, Body);
        var tampered = Encoding.UTF8.GetBytes("""{"externalId":"A-1","title":"X"}""");

        Assert.False(_validator.IsValid(SourceId, ts, signature, tampered, Now));
    }

    [Theory]
    [InlineData(-301)]
    [InlineData(301)]
    public void Timestamp_outside_five_minute_window_is_rejected(int offsetSeconds)
    {
        var ts = Now.AddSeconds(offsetSeconds).ToUnixTimeSeconds().ToString();

        Assert.False(_validator.IsValid(SourceId, ts, Sign(ts, Body), Body, Now));
    }

    [Fact]
    public void Timestamp_at_the_edge_of_the_window_is_accepted()
    {
        var ts = Now.AddSeconds(-300).ToUnixTimeSeconds().ToString();

        Assert.True(_validator.IsValid(SourceId, ts, Sign(ts, Body), Body, Now));
    }

    [Fact]
    public void Unknown_source_is_rejected()
    {
        var ts = Now.ToUnixTimeSeconds().ToString();

        Assert.False(_validator.IsValid("other", ts, Sign(ts, Body), Body, Now));
    }

    [Fact]
    public void Signature_made_with_a_different_secret_is_rejected()
    {
        var ts = Now.ToUnixTimeSeconds().ToString();

        Assert.False(_validator.IsValid(SourceId, ts, Sign(ts, Body, "wrong"), Body, Now));
    }
}
