using Betty.Wallet.Application;
using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;
using Microsoft.Extensions.Logging.Abstractions;

namespace Betty.Wallet.Tests;

public sealed class WalletServiceTests : IDisposable
{
    private readonly TempWallet _wallet = new();
    private readonly Username _player = Make.Player();

    public void Dispose() => _wallet.Dispose();

    [Fact]
    public void A_new_player_starts_with_zero() =>
        Assert.Equal(Money.Zero, _wallet.Service().Login("FACU").Value.Balance);

    [Fact]
    public void Login_rejects_an_invalid_name() =>
        Assert.Equal(ErrorCode.InvalidUsername, _wallet.Service().Login("!").Error.Code);

    [Fact]
    public void Deposits_and_withdrawals_move_the_balance()
    {
        var service = _wallet.Service();

        Assert.Equal(Make.Dollars(10.50m), service.Deposit(_player, Make.Dollars(10.50m)).Value);
        Assert.Equal(Make.Dollars(0.15m), service.Withdraw(_player, Make.Dollars(10.35m)).Value);
    }

    [Fact]
    public void Non_positive_amounts_are_rejected()
    {
        var service = _wallet.Service();

        Assert.Equal(ErrorCode.InvalidAmount, service.Deposit(_player, Money.Zero).Error.Code);
        Assert.Equal(ErrorCode.InvalidAmount, service.Withdraw(_player, new Money(-1)).Error.Code);
    }

    [Fact]
    public void Cannot_withdraw_or_bet_more_than_the_balance()
    {
        var service = _wallet.Service();
        service.Deposit(_player, Money.FromDollars(2));

        Assert.Equal(ErrorCode.InsufficientFunds, service.Withdraw(_player, Money.FromDollars(3)).Error.Code);
        Assert.Equal(ErrorCode.InsufficientFunds, service.PlaceBet(_player, Money.FromDollars(3)).Error.Code);
        Assert.Equal(Money.FromDollars(2), service.GetAccount(_player).Value.Balance);
    }

    [Theory]
    [InlineData(0, 5, new[] { TransactionType.Bet, TransactionType.Deposit })]
    [InlineData(35.35, 40.35, new[] { TransactionType.Win, TransactionType.Bet, TransactionType.Deposit })]
    public void A_bet_takes_the_stake_and_pays_the_win(double win, double expected, TransactionType[] history)
    {
        var service = _wallet.Service(new FixedGame(Make.Dollars((decimal)win)));
        service.Deposit(_player, Money.FromDollars(10));

        var outcome = service.PlaceBet(_player, Money.FromDollars(5)).Value;

        Assert.Equal(Make.Dollars((decimal)expected), outcome.Balance);
        var account = service.GetAccount(_player).Value;
        Assert.Equal(history, service.GetHistory(account, 10).Select(t => t.Type));
        Assert.Equal(outcome.Balance, service.GetHistory(account, 1)[0].BalanceAfter);
    }

    [Fact]
    public void An_invalid_bet_never_reaches_the_wallet() =>
        Assert.Equal(ErrorCode.BetOutOfRange,
            _wallet.Service().PlaceBet(_player, Money.FromDollars(11)).Error.Code);

    [Fact]
    public void A_tampered_wallet_blocks_every_operation()
    {
        var service = _wallet.Service();
        service.Deposit(_player, Money.FromDollars(10));
        _wallet.Sql("UPDATE players SET balance = 999999");

        Assert.Equal(ErrorCode.IntegrityViolation, service.GetAccount(_player).Error.Code);
        Assert.Equal(ErrorCode.IntegrityViolation, service.Deposit(_player, Money.FromDollars(1)).Error.Code);
        Assert.Equal(ErrorCode.IntegrityViolation, service.Withdraw(_player, Money.FromDollars(1)).Error.Code);
        Assert.Equal(ErrorCode.IntegrityViolation, service.PlaceBet(_player, Money.FromDollars(1)).Error.Code);
    }

    [Fact]
    public void The_logging_decorator_returns_the_inner_results()
    {
        var service = new LoggingWalletService(
            _wallet.Service(new FixedGame(Money.Zero)), NullLogger<LoggingWalletService>.Instance);

        var account = service.Login("facu").Value;
        Assert.True(service.Deposit(_player, Money.FromDollars(5)).IsSuccess);
        Assert.True(service.PlaceBet(_player, Money.FromDollars(1)).IsSuccess);
        Assert.False(service.Withdraw(_player, Money.FromDollars(100)).IsSuccess);
        Assert.Equal(Money.FromDollars(4), service.GetAccount(_player).Value.Balance);
        Assert.Equal(2, service.GetHistory(account, 10).Count);
        _wallet.Sql("UPDATE players SET balance = 1");
        Assert.False(service.GetAccount(_player).IsSuccess);
    }
}
