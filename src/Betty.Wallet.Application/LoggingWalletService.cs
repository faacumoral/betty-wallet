using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;
using Microsoft.Extensions.Logging;

namespace Betty.Wallet.Application;

/// <summary>Adds an audit trail to any <see cref="IWalletService"/> without touching its rules.</summary>
public sealed class LoggingWalletService(IWalletService inner, ILogger<LoggingWalletService> logger) : IWalletService
{
    public Result<Account> Login(string? username) =>
        Log(inner.Login(username), $"Login '{username}'", account => $"balance {account.Balance}");

    public Result<Account> GetAccount(Username username) =>
        Log(inner.GetAccount(username), $"Balance of {username}", account => $"balance {account.Balance}");

    public Result<Money> Deposit(Username username, Money amount) =>
        Log(inner.Deposit(username, amount), $"Deposit {amount} by {username}", balance => $"balance {balance}");

    public Result<Money> Withdraw(Username username, Money amount) =>
        Log(inner.Withdraw(username, amount), $"Withdrawal {amount} by {username}", balance => $"balance {balance}");

    public Result<BetOutcome> PlaceBet(Username username, Money amount) =>
        Log(inner.PlaceBet(username, amount), $"Bet {amount} by {username}",
            outcome => $"win {outcome.Win}, balance {outcome.Balance}");

    public IReadOnlyList<Transaction> GetHistory(Account account, int count) => inner.GetHistory(account, count);

    private Result<T> Log<T>(Result<T> result, string operation, Func<T, string> describe)
    {
        if (result.IsSuccess)
        {
            logger.LogInformation("{Operation} succeeded: {Detail}", operation, describe(result.Value));
        }
        else
        {
            var level = result.Error.Code == ErrorCode.IntegrityViolation ? LogLevel.Critical : LogLevel.Warning;
            logger.Log(level, "{Operation} rejected with {Code}: {Reason}",
                operation, result.Error.Code, result.Error.Message);
        }

        return result;
    }
}
