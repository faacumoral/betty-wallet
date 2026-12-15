using Betty.Wallet.Domain.Common;

namespace Betty.Wallet.Domain.Game;

public sealed class SlotGame : ISlotGame
{
    private readonly GameOptions _options;
    private readonly IRandomSource _random;

    public SlotGame(GameOptions options, IRandomSource random)
    {
        options.Validate();
        _options = options;
        _random = random;
    }

    public Result<Money> ValidateBet(Money bet)
    {
        var inRange = bet.Cents >= _options.MinBet * 100 && bet.Cents <= _options.MaxBet * 100;

        return inRange && bet.IsWholeDollars
            ? bet
            : new Error(ErrorCode.BetOutOfRange,
                $"Bets must be whole dollars between ${_options.MinBet:0} and ${_options.MaxBet:0}.");
    }

    public Money Spin(Money bet)
    {
        var tier = PickTier();

        // The win is drawn directly in cents, so there is nothing to round afterwards.
        var exactMin = bet.Cents * tier.MinMultiplier;
        var min = tier.MinExclusive ? decimal.Floor(exactMin) + 1 : decimal.Ceiling(exactMin);
        var max = decimal.Floor(bet.Cents * tier.MaxMultiplier);

        return new Money(_random.Next((int)min, (int)max + 1));
    }

    private PayTier PickTier()
    {
        var roll = _random.Next(0, _options.Tiers.Sum(tier => tier.Weight));

        foreach (var tier in _options.Tiers)
        {
            if (roll < tier.Weight)
            {
                return tier;
            }

            roll -= tier.Weight;
        }

        throw new InvalidOperationException($"The random source returned {roll}, outside the requested range.");
    }
}
