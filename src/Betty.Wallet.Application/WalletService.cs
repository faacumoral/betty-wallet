using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Game;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.Application;

public sealed class WalletService(IWalletStore store, ISlotGame game) : IWalletService
{
    public Result<Account> Login(string? username)
    {
        var parsed = Username.Create(username);
        return parsed.IsSuccess ? store.GetOrCreate(parsed.Value) : parsed.Error;
    }

    public Result<Account> GetAccount(Username username) => store.GetOrCreate(username);

    public Result<Money> Deposit(Username username, Money amount)
    {
        if (amount <= Money.Zero)
        {
            return InvalidAmount();
        }

        var account = store.GetOrCreate(username);
        if (!account.IsSuccess)
        {
            return account.Error;
        }

        return Commit(account.Value, new NewTransaction(TransactionType.Deposit, amount));
    }

    public Result<Money> Withdraw(Username username, Money amount)
    {
        if (amount <= Money.Zero)
        {
            return InvalidAmount();
        }

        var account = store.GetOrCreate(username);
        if (!account.IsSuccess)
        {
            return account.Error;
        }

        if (amount > account.Value.Balance)
        {
            return InsufficientFunds(account.Value.Balance);
        }

        return Commit(account.Value, new NewTransaction(TransactionType.Withdrawal, amount));
    }

    public Result<BetOutcome> PlaceBet(Username username, Money amount)
    {
        var bet = game.ValidateBet(amount);
        if (!bet.IsSuccess)
        {
            return bet.Error;
        }

        var account = store.GetOrCreate(username);
        if (!account.IsSuccess)
        {
            return account.Error;
        }

        if (amount > account.Value.Balance)
        {
            return InsufficientFunds(account.Value.Balance);
        }

        // The round is resolved before anything is written, so the stake and the win are saved together.
        var win = game.Spin(amount);
        List<NewTransaction> movements = [new(TransactionType.Bet, amount)];
        if (win > Money.Zero)
        {
            movements.Add(new(TransactionType.Win, win));
        }

        var saved = store.Commit(account.Value, movements);
        return saved.IsSuccess ? new BetOutcome(amount, win, saved.Value.Balance) : saved.Error;
    }

    public IReadOnlyList<Transaction> GetHistory(Account account, int count) =>
        store.GetHistory(account.PlayerId, count);

    private Result<Money> Commit(Account account, NewTransaction movement)
    {
        var saved = store.Commit(account, [movement]);
        return saved.IsSuccess ? saved.Value.Balance : saved.Error;
    }

    private static Error InvalidAmount() => new(ErrorCode.InvalidAmount, "The amount must be greater than zero.");

    private static Error InsufficientFunds(Money balance) =>
        new(ErrorCode.InsufficientFunds, $"Insufficient funds. Your current balance is: {balance}");
}
