namespace Betty.Wallet.ConsoleApp;

public interface IConsole
{
    /// <summary>Returns null when the input is closed.</summary>
    string? ReadLine();

    void WriteLine(string text = "");
}
