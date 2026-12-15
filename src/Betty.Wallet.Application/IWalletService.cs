using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.Application;

public sealed record BetOutcome(Money Bet, Money Win, Money Balance);

public interface IWalletService
{
    Result<Account> Login(string? username);

    Result<Account> GetAccount(Username username);

    Result<Money> Deposit(Username username, Money amount);

    Result<Money> Withdraw(Username username, Money amount);

    Result<BetOutcome> PlaceBet(Username username, Money amount);

    IReadOnlyList<Transaction> GetHistory(Account account, int count);
}
