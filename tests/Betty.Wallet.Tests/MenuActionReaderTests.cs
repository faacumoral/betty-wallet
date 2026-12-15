using Betty.Wallet.ConsoleApp.Commands;
using Betty.Wallet.ConsoleApp.Input;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.Tests;

public class MenuActionReaderTests
{
    private static readonly ICommand[] Commands = [new Stub("deposit", true), new Stub("balance", false), new ExitCommand()];

    private static readonly ConsoleKeyInfo Up = Press(ConsoleKey.UpArrow);
    private static readonly ConsoleKeyInfo Down = Press(ConsoleKey.DownArrow);
    private static readonly ConsoleKeyInfo Enter = Press(ConsoleKey.Enter, '\r');
    private static readonly ConsoleKeyInfo Back = Press(ConsoleKey.Backspace, '\b');
    private static readonly ConsoleKeyInfo Escape = Press(ConsoleKey.Escape, '\u001b');

    [Fact]
    public void Arrows_move_and_wrap_around()
    {
        Assert.Equal("balance", Read(Down, Enter).Action);
        Assert.Equal("exit", Read(Up, Enter).Action);
        Assert.Equal("balance", Read(Down, Down, Down, Down, Enter).Action);
    }

    [Fact]
    public void Choosing_a_command_with_an_amount_prefills_its_name() =>
        Assert.Equal("deposit 10", Read([Enter, .. Type("10"), Enter]).Action);

    [Fact]
    public void Typing_replaces_the_menu_with_a_prompt()
    {
        var (action, screen) = Read([.. Type("bet 5"), Down, Enter]);

        Assert.Equal("bet 5", action);
        Assert.Equal("bet 5\n", screen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Erasing_the_text_or_pressing_escape_returns_to_the_menu(bool useEscape)
    {
        ConsoleKeyInfo[] clear = useEscape ? [Escape] : [Back];

        Assert.Equal("balance", Read([.. Type("x"), .. clear, Down, Enter]).Action);
    }

    [Fact]
    public void Ignores_keys_that_write_nothing_and_limits_the_length()
    {
        Assert.Equal("deposit ", Read(Press(ConsoleKey.Spacebar, ' '), Back, Press(ConsoleKey.F1), Enter, Enter).Action);
        Assert.Equal(40, Read([.. Type(new string('a', 60)), Enter]).Action!.Length);
    }

    [Fact]
    public void Shows_the_highlighted_option()
    {
        var terminal = new FakeTerminal(Down);

        Assert.Throws<InvalidOperationException>(() => new MenuActionReader(terminal).ReadAction(Commands));

        Assert.Equal("  deposit\n> balance\n  exit\n(arrows + Enter, or just type a command)", terminal.Screen);
    }

    private static (string? Action, string Screen) Read(params ConsoleKeyInfo[] keys)
    {
        var terminal = new FakeTerminal(keys);
        return (new MenuActionReader(terminal).ReadAction(Commands), terminal.Screen);
    }

    private static ConsoleKeyInfo Press(ConsoleKey key, char character = '\0') => new(character, key, false, false, false);

    private static IEnumerable<ConsoleKeyInfo> Type(string text) => text.Select(c => Press(ConsoleKey.A, c));

    private sealed class Stub(string name, bool needsAmount) : ICommand
    {
        public string Name => name;

        public string Usage => name;

        public bool NeedsAmount => needsAmount;

        public CommandFlow Execute(Username player, IReadOnlyList<string> arguments) => CommandFlow.Continue;
    }

    /// <summary>Keeps what would be visible, so erasing and redrawing can be checked.</summary>
    private sealed class FakeTerminal(params ConsoleKeyInfo[] keys) : ITerminal
    {
        private readonly Queue<ConsoleKeyInfo> _keys = new(keys);

        public string Screen { get; private set; } = string.Empty;

        public ConsoleKeyInfo ReadKey() => _keys.Dequeue();

        public void Write(string text) => Screen += text;

        public void Erase(int linesAbove)
        {
            var lines = Screen.Split('\n');
            Screen = string.Concat(lines.Take(lines.Length - 1 - linesAbove).Select(line => line + "\n"));
        }
    }
}
