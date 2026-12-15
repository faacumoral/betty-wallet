using Betty.Wallet.Application;
using Betty.Wallet.ConsoleApp;
using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Game;
using Betty.Wallet.Domain.Players;
using Betty.Wallet.Infrastructure;
using Microsoft.Data.Sqlite;

namespace Betty.Wallet.Tests;

internal static class Make
{
    public static Money Dollars(decimal amount) => new((long)(amount * 100));

    public static Username Player(string name = "facu") => Username.Create(name).Value;

    public static GameOptions Options() => new()
    {
        MinBet = 1,
        MaxBet = 10,
        Tiers =
        [
            new PayTier { Weight = 50 },
            new PayTier { Weight = 40, MinMultiplier = 1, MaxMultiplier = 2 },
            new PayTier { Weight = 10, MinMultiplier = 2, MaxMultiplier = 10, MinExclusive = true },
        ],
    };
}

/// <summary>Returns scripted values, and remembers the ranges it was asked for.</summary>
internal sealed class ScriptedRandom(params int[] values) : IRandomSource
{
    private readonly Queue<int> _values = new(values);

    public List<(int Min, int Max)> Ranges { get; } = [];

    public int Next(int minInclusive, int maxExclusive)
    {
        Ranges.Add((minInclusive, maxExclusive));
        return _values.Dequeue();
    }
}

internal sealed class SeededRandom(int seed) : IRandomSource
{
    private readonly Random _random = new(seed);

    public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
}

/// <summary>A game whose win is decided by the test.</summary>
internal sealed class FixedGame(Money win) : ISlotGame
{
    public Result<Money> ValidateBet(Money bet) => bet;

    public Money Spin(Money bet) => win;
}

internal sealed class FakeConsole(params string[] input) : IConsole
{
    private readonly Queue<string> _input = new(input);

    public List<string> Output { get; } = [];

    public string Text => string.Join('\n', Output);

    public string? ReadLine() => _input.TryDequeue(out var line) ? line : null;

    public void WriteLine(string text = "") => Output.Add(text);
}

/// <summary>A real SQLite database in a temporary folder, removed after the test.</summary>
internal sealed class TempWallet : IDisposable
{
    public TempWallet()
    {
        Folder = Directory.CreateTempSubdirectory("betty-wallet-").FullName;
        DatabasePath = Path.Combine(Folder, "wallet.db");
        Store = CreateStore();
    }

    public string Folder { get; }

    public string DatabasePath { get; }

    public SqliteWalletStore Store { get; }

    public SqliteWalletStore CreateStore(byte key = 7) => new(
        DatabasePath,
        new HmacAccountSigner(Enumerable.Repeat(key, HmacAccountSigner.KeySize).ToArray()),
        TimeProvider.System);

    public WalletService Service(ISlotGame? game = null) =>
        new(Store, game ?? new SlotGame(Make.Options(), new SeededRandom(1)));

    /// <summary>Edits the database behind the application's back.</summary>
    public void Sql(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={DatabasePath};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public void Dispose() => Directory.Delete(Folder, recursive: true);
}
