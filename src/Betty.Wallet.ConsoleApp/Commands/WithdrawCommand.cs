using Betty.Wallet.Application;
using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.ConsoleApp.Commands;

public sealed class WithdrawCommand(IWalletService wallet, IConsole console) : AmountCommand(console)
{
    public override string Name => "withdraw";

    protected override string Run(Username player, Money amount)
    {
        var result = wallet.Withdraw(player, amount);
        return result.IsSuccess
            ? $"Your withdrawal of {amount} was successful. Your current balance is: {result.Value}"
            : result.Error.Message;
    }
}
