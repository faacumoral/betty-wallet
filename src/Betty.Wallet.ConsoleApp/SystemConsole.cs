using System.Diagnostics.CodeAnalysis;

namespace Betty.Wallet.ConsoleApp;

[ExcludeFromCodeCoverage(Justification = "Thin adapter over System.Console.")]
public sealed class SystemConsole : IConsole
{
    public string? ReadLine() => Console.ReadLine();

    public void WriteLine(string text = "") => Console.WriteLine(text);
}
