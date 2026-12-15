using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Game;
using Betty.Wallet.Infrastructure;

namespace Betty.Wallet.Tests;

public class SlotGameTests
{
    [Theory]
    [InlineData("1")]
    [InlineData("10")]
    public void Accepts_both_bet_limits(string amount)
    {
        Money.TryParse(amount, out var bet);

        Assert.True(Game().ValidateBet(bet).IsSuccess);
    }

    [Theory]
    [InlineData("0.99")]
    [InlineData("5.50")]
    [InlineData("11")]
    public void Rejects_bets_out_of_range_or_with_cents(string amount)
    {
        Money.TryParse(amount, out var bet);

        Assert.Equal(ErrorCode.BetOutOfRange, Game().ValidateBet(bet).Error.Code);
    }

    [Theory]
    [InlineData(0, 0, 1)]            // losing tier pays nothing
    [InlineData(49, 0, 1)]
    [InlineData(50, 1000, 2001)]     // x1 to x2, both included
    [InlineData(89, 1000, 2001)]
    [InlineData(90, 2001, 10001)]    // above x2 up to x10
    [InlineData(99, 2001, 10001)]
    public void Each_roll_selects_its_tier_and_win_range(int roll, int min, int maxExclusive)
    {
        var random = new ScriptedRandom(roll, min);

        var win = new SlotGame(Make.Options(), random).Spin(Money.FromDollars(10));

        Assert.Equal(new Money(min), win);
        Assert.Equal([(0, 100), (min, maxExclusive)], random.Ranges);
    }

    [Fact]
    public void Fails_loudly_if_the_random_source_leaves_the_requested_range() =>
        Assert.Throws<InvalidOperationException>(() =>
            new SlotGame(Make.Options(), new ScriptedRandom(100)).Spin(Money.FromDollars(1)));

    [Fact]
    public void A_million_rounds_match_the_pay_table_and_an_rtp_of_120_percent()
    {
        const int rounds = 1_000_000;
        var game = new SlotGame(Make.Options(), new SeededRandom(2024));
        var bet = Money.FromDollars(10);
        long losses = 0, upToDouble = 0, bigWins = 0, paid = 0;

        for (var i = 0; i < rounds; i++)
        {
            var win = game.Spin(bet).Cents;
            paid += win;
            if (win == 0) losses++;
            else if (win <= bet.Cents * 2) upToDouble++;
            else bigWins++;
        }

        Assert.InRange((double)losses / rounds, 0.495, 0.505);
        Assert.InRange((double)upToDouble / rounds, 0.395, 0.405);
        Assert.InRange((double)bigWins / rounds, 0.095, 0.105);
        Assert.InRange((double)paid / (rounds * bet.Cents), 1.19, 1.21);
    }

    [Fact]
    public void The_system_random_source_stays_in_range()
    {
        var random = new SystemRandomSource();

        Assert.All(Enumerable.Range(0, 100), _ => Assert.InRange(random.Next(5, 8), 5, 7));
    }

    public static TheoryData<GameOptions> BrokenOptions => new()
    {
        new GameOptions { MinBet = 0, MaxBet = 10, Tiers = Make.Options().Tiers },
        new GameOptions { MinBet = 5, MaxBet = 4, Tiers = Make.Options().Tiers },
        new GameOptions { MinBet = 1.5m, MaxBet = 10, Tiers = Make.Options().Tiers },
        new GameOptions { MinBet = 1, MaxBet = 10 },
        new GameOptions { MinBet = 1, MaxBet = 10, Tiers = [new PayTier { Weight = 0 }] },
        new GameOptions { MinBet = 1, MaxBet = 10, Tiers = [new PayTier { Weight = 1, MinMultiplier = 2 }] },
        new GameOptions { MinBet = 1, MaxBet = 10, Tiers = [new PayTier { Weight = 1, MinExclusive = true }] },
    };

    [Theory]
    [MemberData(nameof(BrokenOptions), DisableDiscoveryEnumeration = true)]
    public void Refuses_to_start_with_a_broken_configuration(GameOptions options) =>
        Assert.Throws<InvalidOperationException>(() => new SlotGame(options, new SeededRandom(1)));

    private static SlotGame Game() => new(Make.Options(), new SeededRandom(1));
}
