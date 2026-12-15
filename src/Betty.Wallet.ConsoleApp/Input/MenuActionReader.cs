using Betty.Wallet.ConsoleApp.Commands;

namespace Betty.Wallet.ConsoleApp.Input;

/// <summary>
/// A menu driven by the arrow keys that turns into a text prompt as soon as the player types.
/// Choosing a command that needs an amount pre-fills the prompt with its name.
/// </summary>
public sealed class MenuActionReader(ITerminal terminal) : IActionReader
{
    private const int MaxLength = 40;
    private const string Hint = "(arrows + Enter, or just type a command)";

    public string? ReadAction(IReadOnlyList<ICommand> commands)
    {
        var selected = 0;
        var typed = string.Empty;
        var linesAbove = Draw(commands, selected, typed);

        while (true)
        {
            var key = terminal.ReadKey();
            var inMenu = typed.Length == 0;

            switch (key.Key)
            {
                case ConsoleKey.UpArrow when inMenu:
                    selected = (selected + commands.Count - 1) % commands.Count;
                    break;
                case ConsoleKey.DownArrow when inMenu:
                    selected = (selected + 1) % commands.Count;
                    break;
                case ConsoleKey.Enter when !inMenu:
                    return Submit(typed, linesAbove);
                case ConsoleKey.Enter when commands[selected].NeedsAmount:
                    typed = commands[selected].Name + " ";
                    break;
                case ConsoleKey.Enter:
                    return Submit(commands[selected].Name, linesAbove);
                case ConsoleKey.Escape:
                    typed = string.Empty;
                    break;
                case ConsoleKey.Backspace when !inMenu:
                    typed = typed[..^1];
                    break;
                default:
                    if (char.IsControl(key.KeyChar) || (inMenu && key.KeyChar == ' ') || typed.Length == MaxLength)
                    {
                        continue;
                    }

                    typed += key.KeyChar;
                    break;
            }

            terminal.Erase(linesAbove);
            linesAbove = Draw(commands, selected, typed);
        }
    }

    /// <summary>Writes the menu or the prompt and returns how many lines sit above the cursor.</summary>
    private int Draw(IReadOnlyList<ICommand> commands, int selected, string typed)
    {
        if (typed.Length > 0)
        {
            terminal.Write(typed);
            return 0;
        }

        var options = commands.Select((command, index) => (index == selected ? "> " : "  ") + command.Name);
        terminal.Write(string.Join('\n', options.Append(Hint)));
        return commands.Count;
    }

    /// <summary>Leaves only the chosen command line on screen, as if it had been typed.</summary>
    private string Submit(string action, int linesAbove)
    {
        terminal.Erase(linesAbove);
        terminal.Write(action + "\n");
        return action;
    }
}
