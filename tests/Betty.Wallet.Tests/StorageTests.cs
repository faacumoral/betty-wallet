using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;
using Betty.Wallet.Infrastructure;
using Microsoft.Data.Sqlite;

namespace Betty.Wallet.Tests;

public sealed class SqliteWalletStoreTests : IDisposable
{
    private readonly TempWallet _wallet = new();
    private readonly Username _player = Make.Player();

    public void Dispose() => _wallet.Dispose();

    [Fact]
    public void The_balance_survives_a_restart()
    {
        Deposit(10);

        Assert.Equal(Money.FromDollars(10), _wallet.CreateStore().GetOrCreate(_player).Value.Balance);
    }

    [Fact]
    public void A_second_write_from_a_stale_read_is_rejected_and_saves_nothing()
    {
        Deposit(10);
        var first = _wallet.Store.GetOrCreate(_player).Value;
        var second = _wallet.Store.GetOrCreate(_player).Value;
        NewTransaction[] bet = [new(TransactionType.Bet, Money.FromDollars(10))];

        Assert.True(_wallet.Store.Commit(first, bet).IsSuccess);
        Assert.Equal(ErrorCode.ConcurrentModification, _wallet.Store.Commit(second, bet).Error.Code);

        Assert.Equal(Money.Zero, _wallet.Store.GetOrCreate(_player).Value.Balance);
        Assert.Equal(2, _wallet.Store.GetHistory(first.PlayerId, 10).Count);
    }

    [Fact]
    public void Simultaneous_bets_never_leave_the_wallet_inconsistent()
    {
        Deposit(100);
        var succeeded = 0;

        Parallel.For(0, 40, _ =>
        {
            if (_wallet.Service(new FixedGame(Money.Zero)).PlaceBet(_player, Money.FromDollars(1)).IsSuccess)
            {
                Interlocked.Increment(ref succeeded);
            }
        });

        var account = _wallet.Store.GetOrCreate(_player).Value;
        Assert.InRange(succeeded, 1, 40);
        Assert.Equal(Money.FromDollars(100 - succeeded), account.Balance);
    }

    [Fact]
    public void A_failure_halfway_rolls_everything_back()
    {
        Deposit(10);
        var account = _wallet.Store.GetOrCreate(_player).Value;

        // The second movement breaks a database constraint after the first one was already inserted.
        Assert.Throws<SqliteException>(() => _wallet.Store.Commit(account,
            [new(TransactionType.Bet, Money.FromDollars(5)), new(TransactionType.Win, Money.Zero)]));

        Assert.Equal(account, _wallet.Store.GetOrCreate(_player).Value);
        Assert.Single(_wallet.Store.GetHistory(account.PlayerId, 10));
    }

    [Theory]
    [InlineData("UPDATE players SET balance = 500000")]
    [InlineData("UPDATE players SET signature = x'00'")]
    [InlineData("UPDATE players SET version = 99")]
    [InlineData("UPDATE transactions SET amount = 500000")]
    [InlineData("DELETE FROM transactions")]
    public void Detects_manual_edits(string sql)
    {
        Deposit(10);
        _wallet.Sql(sql);

        Assert.Equal(ErrorCode.IntegrityViolation, _wallet.Store.GetOrCreate(_player).Error.Code);
    }

    [Fact]
    public void A_wallet_signed_with_another_key_is_not_trusted()
    {
        Deposit(10);

        Assert.False(_wallet.CreateStore(key: 9).GetOrCreate(_player).IsSuccess);
    }

    [Fact]
    public void The_signing_key_is_created_once_and_reused()
    {
        var path = Path.Combine(_wallet.Folder, "keys", "signing.key");

        var first = SigningKeyFile.LoadOrCreate(path);

        Assert.Equal(HmacAccountSigner.KeySize, first.Length);
        Assert.Equal(first, SigningKeyFile.LoadOrCreate(path));
    }

    [Fact]
    public void A_short_signing_key_is_refused() =>
        Assert.Throws<ArgumentException>(() => new HmacAccountSigner(new byte[8]));

    private void Deposit(long dollars) => _wallet.Store.Commit(
        _wallet.Store.GetOrCreate(_player).Value,
        [new NewTransaction(TransactionType.Deposit, Money.FromDollars(dollars))]);
}
