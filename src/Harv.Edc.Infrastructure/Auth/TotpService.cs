using System.Security.Cryptography;
using Harv.Edc.Application.Abstractions;

namespace Harv.Edc.Infrastructure.Auth;

public sealed class TotpService : ITotpService
{
    private const int SecretSize = 20;
    private const int StepSeconds = 30;
    private const int Window = 1;

    public string GenerateSecret() => Base32Encode(RandomNumberGenerator.GetBytes(SecretSize));

    public bool Validate(string secret, string code)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(code))
            return false;
        var normalized = code.Replace(" ", "").Replace("-", "");
        byte[] key;
        try
        {
            key = Base32Decode(secret);
        }
        catch (FormatException)
        {
            return false;
        }
        var step = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / StepSeconds;
        for (var offset = -Window; offset <= Window; offset++)
        {
            if (string.Equals(Compute(key, step + offset), normalized, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    public string BuildUri(string secret, string issuer, string accountName) =>
        $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(accountName)}" +
        $"?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits=6&period={StepSeconds}";

    private static string Compute(byte[] key, long step)
    {
        var counter = new byte[8];
        for (var i = 7; i >= 0; i--)
        {
            counter[i] = (byte)(step & 0xFF);
            step >>= 8;
        }
        var hash = HMACSHA1.HashData(key, counter);
        var offset = hash[^1] & 0x0F;
        var value = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (value % 1_000_000).ToString("D6");
    }

    private static string Base32Encode(byte[] data)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var result = new char[(int)Math.Ceiling(data.Length * 8.0 / 5.0)];
        var buffer = 0;
        var bits = 0;
        var index = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                result[index++] = alphabet[(buffer >> (bits - 5)) & 0x1F];
                bits -= 5;
            }
        }
        if (bits > 0)
            result[index++] = alphabet[(buffer << (5 - bits)) & 0x1F];
        return new string(result, 0, index);
    }

    private static byte[] Base32Decode(string value)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var normalized = value.Trim().TrimEnd('=').ToUpperInvariant();
        var output = new List<byte>(normalized.Length * 5 / 8);
        var buffer = 0;
        var bits = 0;
        foreach (var c in normalized)
        {
            var index = alphabet.IndexOf(c);
            if (index < 0)
                throw new FormatException("Invalid base32 character.");
            buffer = (buffer << 5) | index;
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }
        return output.ToArray();
    }
}
