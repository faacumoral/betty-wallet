namespace Betty.Wallet.ConsoleApp.Input;

using Betty.Wallet.ConsoleApp.Commands;

/// <summary>Plain line input, used when the console is redirected and there are no keys to read.</summary>
public sealed class LineActionReader(IConsole console) : IActionReader
{
    public string? ReadAction(IReadOnlyList<ICommand> commands) => console.ReadLine();
}
