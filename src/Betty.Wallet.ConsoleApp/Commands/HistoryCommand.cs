using System.Globalization;
using Betty.Wallet.Application;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.ConsoleApp.Commands;

public sealed class HistoryCommand(IWalletService wallet, IConsole console) : ICommand
{
    private const int Count = 10;

    public string Name => "history";

    public string Usage => Name;

    public CommandFlow Execute(Username player, IReadOnlyList<string> arguments)
    {
        var account = wallet.GetAccount(player);
        if (!account.IsSuccess)
        {
            console.WriteLine(account.Error.Message);
            return CommandFlow.Continue;
        }

        var history = wallet.GetHistory(account.Value, Count);
        if (history.Count == 0)
        {
            console.WriteLine("You have no transactions yet.");
        }

        foreach (var item in history)
        {
            var date = item.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            console.WriteLine($"{date}  {item.Type,-10}  {item.Amount,12}  balance {item.BalanceAfter}");
        }

        return CommandFlow.Continue;
    }
}
