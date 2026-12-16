using System.Security.Cryptography;
using System.Text;
using Harv.Edc.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Harv.Edc.Infrastructure.Auth;

public sealed class AesSecretProtector : ISecretProtector
{
    private const string Prefix = "v1.";
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _encryptionKey;
    private readonly byte[] _hashKey;

    public AesSecretProtector(IConfiguration configuration)
    {
        byte[]? master = null;
        var configured = configuration["Security:MasterKey"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            try
            {
                master = Convert.FromBase64String(configured);
            }
            catch (FormatException)
            {
                // Fall through to the validation error below.
            }
        }
        if (master is not { Length: 32 })
            throw new InvalidOperationException("Security:MasterKey must be configured as a base64-encoded 32-byte key.");

        _encryptionKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32,
            info: "edc/totp-secret-encryption/v1"u8.ToArray());
        _hashKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32,
            info: "edc/recovery-code-hmac/v1"u8.ToArray());
    }

    public string Protect(string plaintext)
    {
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var tag = new byte[TagSize];
        var ciphertext = new byte[plaintextBytes.Length];
        using (var aes = new AesGcm(_encryptionKey, TagSize))
            aes.Encrypt(nonce, plaintextBytes, ciphertext, tag);
        return Prefix + Convert.ToBase64String(nonce.Concat(tag).Concat(ciphertext).ToArray());
    }

    public string Unprotect(string value)
    {
        if (!value.StartsWith(Prefix, StringComparison.Ordinal))
            return value;

        var data = Convert.FromBase64String(value[Prefix.Length..]);
        if (data.Length < NonceSize + TagSize)
            throw new InvalidOperationException("The stored secret is malformed.");
        var nonce = data[..NonceSize];
        var tag = data[NonceSize..(NonceSize + TagSize)];
        var ciphertext = data[(NonceSize + TagSize)..];
        var plaintext = new byte[ciphertext.Length];
        using (var aes = new AesGcm(_encryptionKey, TagSize))
            aes.Decrypt(nonce, ciphertext, tag, plaintext);
        return Encoding.UTF8.GetString(plaintext);
    }

    public string KeyedHash(string value) =>
        Convert.ToHexString(HMACSHA256.HashData(_hashKey, Encoding.UTF8.GetBytes(value.Trim().ToLowerInvariant())));
}
