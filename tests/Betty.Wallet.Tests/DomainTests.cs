using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.Tests;

public class MoneyTests
{
    [Theory]
    [InlineData("10", 1000)]
    [InlineData("44.00", 4400)]
    [InlineData("0.01", 1)]
    [InlineData("10.5", 1050)]
    public void Parses_positive_amounts_into_cents(string text, long cents)
    {
        Assert.True(Money.TryParse(text, out var money));
        Assert.Equal(cents, money.Cents);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("+5")]
    [InlineData("10.999")]
    [InlineData("10,50")]
    [InlineData("1,000")]
    [InlineData("1e3")]
    [InlineData("1000000001")]
    public void Rejects_invalid_amounts(string? text) => Assert.False(Money.TryParse(text, out _));

    [Fact]
    public void Arithmetic_and_comparisons_work_on_cents()
    {
        var ten = Money.FromDollars(10);
        var three = new Money(300);

        Assert.Equal(new Money(1300), ten + three);
        Assert.Equal(new Money(700), ten - three);
        Assert.True(ten > three && three < ten && ten >= three && three <= ten);
        Assert.True(ten.CompareTo(three) > 0);
        Assert.Equal("$10.00", ten.ToString());
        Assert.False(new Money(150).IsWholeDollars);
    }
}

public class UsernameTests
{
    [Theory]
    [InlineData("Facu", "facu")]
    [InlineData("  player99  ", "player99")]
    public void Is_case_insensitive_and_trimmed(string input, string expected) =>
        Assert.Equal(expected, Username.Create(input).Value.ToString());

    [Theory]
    [InlineData(null)]
    [InlineData("ab")]
    [InlineData("abcdefghijklmnopqrstu")]
    [InlineData("with space")]
    [InlineData("semi;colon")]
    [InlineData("EXIT")]
    public void Rejects_invalid_names(string? input) =>
        Assert.Equal(ErrorCode.InvalidUsername, Username.Create(input).Error.Code);
}

public class ResultTests
{
    [Fact]
    public void Exposes_only_the_side_that_exists()
    {
        Result<int> ok = 1;
        Result<int> failed = new Error(ErrorCode.InvalidAmount, "nope");

        Assert.Throws<InvalidOperationException>(() => ok.Error);
        Assert.Throws<InvalidOperationException>(() => failed.Value);
    }
}
