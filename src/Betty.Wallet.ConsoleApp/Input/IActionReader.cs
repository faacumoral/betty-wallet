using Betty.Wallet.ConsoleApp.Commands;

namespace Betty.Wallet.ConsoleApp.Input;

/// <summary>Asks the player for their next action, returned as a command line such as "deposit 10".</summary>
public interface IActionReader
{
    /// <summary>Returns null when the input is closed.</summary>
    string? ReadAction(IReadOnlyList<ICommand> commands);
}
