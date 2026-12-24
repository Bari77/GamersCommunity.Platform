using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Platform.Consumer.Configuration;

namespace Platform.Consumer.Security;

/// <summary>
/// Turns an email into a keyed hash: it recognizes an address, but nobody can read or guess it back without the key.
/// </summary>
public sealed class EmailFingerprint(IOptions<MessageEncryptionSettings> settings)
{
    // Derived, so that the key of the messages is never used for something else.
    private readonly byte[] _key = HMACSHA256.HashData(Convert.FromBase64String(settings.Value.Key), "banned-email"u8);

    public string Of(string email) =>
        Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(email.Trim().ToUpperInvariant())));
}
