using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.ConsoleApp.Commands;

public sealed class LogoutCommand : ICommand
{
    public string Name => "logout";

    public string Usage => Name;

    public CommandFlow Execute(Username player, IReadOnlyList<string> arguments) => CommandFlow.Logout;
}

public sealed class ExitCommand : ICommand
{
    public string Name => "exit";

    public string Usage => Name;

    public CommandFlow Execute(Username player, IReadOnlyList<string> arguments) => CommandFlow.Exit;
}
