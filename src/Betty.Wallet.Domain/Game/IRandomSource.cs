namespace Betty.Wallet.Domain.Game;

public interface IRandomSource
{
    /// <summary>Returns a number in [minInclusive, maxExclusive).</summary>
    int Next(int minInclusive, int maxExclusive);
}
