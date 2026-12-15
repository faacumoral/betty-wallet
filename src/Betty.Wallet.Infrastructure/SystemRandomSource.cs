using System.Security.Cryptography;
using Betty.Wallet.Domain.Game;

namespace Betty.Wallet.Infrastructure;

/// <summary>Uses a cryptographically secure generator, as expected from a real-money game.</summary>
public sealed class SystemRandomSource : IRandomSource
{
    public int Next(int minInclusive, int maxExclusive) => RandomNumberGenerator.GetInt32(minInclusive, maxExclusive);
}
