namespace Betty.Wallet.ConsoleApp.Input;

/// <summary>The key-by-key features of an interactive console.</summary>
public interface ITerminal
{
    ConsoleKeyInfo ReadKey();

    void Write(string text);

    /// <summary>Clears the current line and the given number above it, leaving the cursor at the top one.</summary>
    void Erase(int linesAbove);
}
