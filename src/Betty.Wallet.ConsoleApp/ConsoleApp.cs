using Betty.Wallet.Application;
using Betty.Wallet.ConsoleApp.Commands;
using Betty.Wallet.ConsoleApp.Input;
using Betty.Wallet.Domain.Players;
using Microsoft.Extensions.Logging;

namespace Betty.Wallet.ConsoleApp;

/// <summary>The interactive loop: asks for a player, then dispatches their commands.</summary>
public sealed class ConsoleApp(
    IConsole console,
    IWalletService wallet,
    IEnumerable<ICommand> commands,
    IActionReader actions,
    ILogger<ConsoleApp> logger)
{
    private readonly IReadOnlyList<ICommand> _menu = commands.ToList();

    private readonly Dictionary<string, ICommand> _commands =
        commands.ToDictionary(command => command.Name, StringComparer.OrdinalIgnoreCase);

    public void Run()
    {
        var flow = CommandFlow.Continue;
        while (flow != CommandFlow.Exit)
        {
            var player = Login();
            flow = player is null ? CommandFlow.Exit : PlaySession(player);
        }

        console.WriteLine("Thank you for playing! Hope to see you again soon.");
    }

    /// <summary>Returns null when the player wants to leave.</summary>
    private Username? Login()
    {
        while (true)
        {
            console.WriteLine("Please, enter your username:");
            var input = console.ReadLine()?.Trim();
            if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            Username? player = null;
            Guard(() =>
            {
                var account = wallet.Login(input);
                if (!account.IsSuccess)
                {
                    console.WriteLine(account.Error.Message);
                    return;
                }

                player = account.Value.Username;
                console.WriteLine($"Welcome, {player}! Your current balance is: {account.Value.Balance}");
            });
            console.WriteLine();

            if (player is not null)
            {
                return player;
            }
        }
    }

    private CommandFlow PlaySession(Username player)
    {
        var flow = CommandFlow.Continue;
        while (flow == CommandFlow.Continue)
        {
            console.WriteLine("Please, submit action:");
            var line = actions.ReadAction(_menu);
            if (line is null)
            {
                return CommandFlow.Exit;
            }

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0 || !_commands.TryGetValue(parts[0], out var command))
            {
                console.WriteLine("Unknown action. Available: " +
                    string.Join(", ", _menu.Select(c => c.Usage)));
            }
            else
            {
                Guard(() => flow = command.Execute(player, parts[1..]));
            }

            console.WriteLine();
        }

        return flow;
    }

    /// <summary>Keeps the application alive on unexpected failures and records their full detail.</summary>
    private void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unexpected error");
            console.WriteLine("Something went wrong. Check your balance and history, then try again.");
        }
    }
}
