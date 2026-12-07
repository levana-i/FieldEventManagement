using System.Security.Cryptography;
using System.Text;

namespace FieldEvents.Agent.Reception;

/// <summary>Verifies HMAC-SHA256(sourceSecret, "{timestamp}.{rawBody}") signatures.</summary>
public class HmacValidator(IReadOnlyDictionary<string, string> sourceSecrets)
{
    public static readonly TimeSpan AllowedClockSkew = TimeSpan.FromMinutes(5);

    public bool IsValid(string? sourceId, string? timestamp, string? signatureHex, ReadOnlySpan<byte> body, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(sourceId) || !sourceSecrets.TryGetValue(sourceId, out var secret)
            || string.IsNullOrEmpty(secret))
            return false;

        if (!long.TryParse(timestamp, out var unixSeconds))
            return false;

        // Compare in seconds: DateTimeOffset.FromUnixTimeSeconds throws for out-of-range values.
        if (Math.Abs(now.ToUnixTimeSeconds() - unixSeconds) > AllowedClockSkew.TotalSeconds)
            return false;

        byte[] provided;
        try { provided = Convert.FromHexString(signatureHex ?? string.Empty); }
        catch (FormatException) { return false; }

        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(secret));
        hmac.AppendData(Encoding.UTF8.GetBytes(timestamp + "."));
        hmac.AppendData(body);
        var expected = hmac.GetHashAndReset();

        return CryptographicOperations.FixedTimeEquals(provided, expected);
    }
}
