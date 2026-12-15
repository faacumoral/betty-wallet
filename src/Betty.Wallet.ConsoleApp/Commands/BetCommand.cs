using Betty.Wallet.Application;
using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.ConsoleApp.Commands;

public sealed class BetCommand(IWalletService wallet, IConsole console) : AmountCommand(console)
{
    public override string Name => "bet";

    protected override string Run(Username player, Money amount)
    {
        var result = wallet.PlaceBet(player, amount);
        if (!result.IsSuccess)
        {
            return result.Error.Message;
        }

        var (_, win, balance) = result.Value;
        return win > Money.Zero
            ? $"Congrats - you won {win}! Your current balance is: {balance}"
            : $"No luck this time! Your current balance is: {balance}";
    }
}
