using System.Security.Cryptography;
using System.Text;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.Infrastructure;

/// <summary>Detects balances edited directly in the database by signing them with a secret key.</summary>
public sealed class HmacAccountSigner : IAccountSigner
{
    public const int KeySize = 32;

    private readonly byte[] _key;

    public HmacAccountSigner(byte[] key)
    {
        if (key.Length < KeySize)
        {
            throw new ArgumentException($"The signing key must have at least {KeySize} bytes.", nameof(key));
        }

        _key = key;
    }

    public byte[] Sign(Account account)
    {
        var payload = $"{account.PlayerId}|{account.Username.Value}|{account.Balance.Cents}|{account.Version}";
        return HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload));
    }

    public bool Verify(Account account, byte[] signature) =>
        CryptographicOperations.FixedTimeEquals(Sign(account), signature);
}
