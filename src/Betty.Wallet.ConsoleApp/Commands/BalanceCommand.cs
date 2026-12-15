using Betty.Wallet.Application;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.ConsoleApp.Commands;

public sealed class BalanceCommand(IWalletService wallet, IConsole console) : ICommand
{
    public string Name => "balance";

    public string Usage => Name;

    public CommandFlow Execute(Username player, IReadOnlyList<string> arguments)
    {
        var account = wallet.GetAccount(player);
        console.WriteLine(account.IsSuccess
            ? $"Your current balance is: {account.Value.Balance}"
            : account.Error.Message);
        return CommandFlow.Continue;
    }
}
