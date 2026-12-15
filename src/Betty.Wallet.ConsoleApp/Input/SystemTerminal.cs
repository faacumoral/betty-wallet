using System.Diagnostics.CodeAnalysis;

namespace Betty.Wallet.ConsoleApp.Input;

[ExcludeFromCodeCoverage(Justification = "Thin adapter over System.Console.")]
public sealed class SystemTerminal : ITerminal
{
    public ConsoleKeyInfo ReadKey() => Console.ReadKey(intercept: true);

    public void Write(string text) => Console.Write(text);

    public void Erase(int linesAbove)
    {
        var top = Math.Max(0, Console.CursorTop - linesAbove);
        var blank = new string(' ', Math.Max(0, Console.WindowWidth - 1));

        for (var line = top; line <= top + linesAbove; line++)
        {
            Console.SetCursorPosition(0, line);
            Console.Write(blank);
        }

        Console.SetCursorPosition(0, top);
    }
}
