namespace Betty.Wallet.Domain.Game;

/// <summary>
/// One band of the pay table. <see cref="Weight"/> is relative to the sum of all weights.
/// <see cref="MinExclusive"/> keeps two adjacent bands from both paying the shared boundary.
/// </summary>
public sealed class PayTier
{
    public int Weight { get; init; }
    public decimal MinMultiplier { get; init; }
    public decimal MaxMultiplier { get; init; }
    public bool MinExclusive { get; init; }
}

public sealed class GameOptions
{
    public decimal MinBet { get; init; }
    public decimal MaxBet { get; init; }
    public IReadOnlyList<PayTier> Tiers { get; init; } = [];

    /// <summary>Fails fast on a configuration that would break the game at runtime.</summary>
    public void Validate()
    {
        Require(MinBet >= 1 && MaxBet >= MinBet && MaxBet <= 10_000, "Bet limits must satisfy 1 <= MinBet <= MaxBet <= 10000.");
        Require(MinBet % 1 == 0 && MaxBet % 1 == 0, "Bet limits must be whole dollars.");
        Require(Tiers.Count > 0, "At least one pay tier is required.");

        foreach (var tier in Tiers)
        {
            Require(tier.Weight > 0, "Every tier needs a positive weight.");
            Require(tier.MinMultiplier >= 0 && tier.MaxMultiplier >= tier.MinMultiplier && tier.MaxMultiplier <= 1_000,
                "Every tier must satisfy 0 <= MinMultiplier <= MaxMultiplier <= 1000.");
            Require(!tier.MinExclusive || tier.MaxMultiplier > tier.MinMultiplier,
                "A tier with an exclusive minimum needs a wider range.");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Invalid game configuration: " + message);
        }
    }
}
