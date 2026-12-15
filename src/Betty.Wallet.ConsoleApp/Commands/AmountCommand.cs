using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.ConsoleApp.Commands;

/// <summary>Shared input handling for the commands that take one positive amount.</summary>
public abstract class AmountCommand(IConsole console) : ICommand
{
    public abstract string Name { get; }

    public string Usage => $"{Name} <amount>";

    public bool NeedsAmount => true;

    public CommandFlow Execute(Username player, IReadOnlyList<string> arguments)
    {
        if (arguments.Count == 1 && Money.TryParse(arguments[0], out var amount))
        {
            console.WriteLine(Run(player, amount));
        }
        else
        {
            console.WriteLine($"Usage: {Usage} (a positive number with up to two decimals, e.g. 10 or 10.50)");
        }

        return CommandFlow.Continue;
    }

    /// <summary>Performs the operation and returns the message for the player.</summary>
    protected abstract string Run(Username player, Money amount);
}
