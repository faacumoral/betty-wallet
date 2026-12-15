using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.ConsoleApp.Commands;

public enum CommandFlow
{
    Continue,
    Logout,
    Exit,
}

/// <summary>A console command. Adding one means adding a class and registering it.</summary>
public interface ICommand
{
    string Name { get; }

    /// <summary>How the command is typed, e.g. "deposit &lt;amount&gt;".</summary>
    string Usage { get; }

    CommandFlow Execute(Username player, IReadOnlyList<string> arguments);
}
