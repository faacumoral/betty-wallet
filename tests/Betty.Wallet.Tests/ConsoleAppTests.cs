using Betty.Wallet.Application;
using Betty.Wallet.ConsoleApp;
using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Betty.Wallet.Tests;

/// <summary>Drives the real application, wired by the real composition root, with scripted input.</summary>
public sealed class ConsoleAppTests : IDisposable
{
    private readonly TempWallet _wallet = new();

    public void Dispose() => _wallet.Dispose();

    [Fact]
    public void Plays_a_whole_session()
    {
        var console = Run("Facu", "DEPOSIT 10", "bet 5", "balance", "withdraw 1.50", "history", "exit");

        Assert.Contains("Welcome, facu! Your current balance is: $0.00", console.Text);
        Assert.Contains("Your deposit of $10.00 was successful. Your current balance is: $10.00", console.Text);
        Assert.Matches(@"(Congrats - you won \$|No luck this time!)", console.Text);
        Assert.Contains("Your withdrawal of $1.50 was successful.", console.Text);
        Assert.Contains("Deposit", console.Text);
        Assert.Contains("Thank you for playing! Hope to see you again soon.", console.Text);
    }

    [Fact]
    public void Reports_win_and_loss()
    {
        var lost = Run(new FixedGame(Money.Zero), "facu", "deposit 10", "bet 5");
        var won = Run(new FixedGame(Make.Dollars(7.5m)), "other", "deposit 10", "bet 5");

        Assert.Contains("No luck this time! Your current balance is: $5.00", lost.Text);
        Assert.Contains("Congrats - you won $7.50! Your current balance is: $12.50", won.Text);
    }

    [Fact]
    public void Explains_wrong_input()
    {
        var console = Run("!", "facu", "history", "", "jump", "deposit", "deposit -1", "withdraw 5", "bet 50", "bet 5");

        Assert.Contains("A username has 3 to 20 letters or digits", console.Text);
        Assert.Contains("You have no transactions yet.", console.Text);
        Assert.Contains("Unknown action. Available: deposit <amount>", console.Text);
        Assert.Contains("Usage: deposit <amount>", console.Text);
        Assert.Contains("Insufficient funds. Your current balance is: $0.00", console.Text);
        Assert.Contains("Bets must be whole dollars between $1 and $10.", console.Text);
    }

    [Fact]
    public void Logout_returns_to_the_username_prompt()
    {
        var console = Run("first", "deposit 5", "logout", "second", "balance", "logout", "exit");

        Assert.Contains("Welcome, second! Your current balance is: $0.00", console.Text);
        Assert.Equal(3, console.Output.Count(line => line == "Please, enter your username:"));
    }

    [Fact]
    public void Shows_the_integrity_error_for_a_tampered_wallet()
    {
        Run("facu", "deposit 5");
        var sessionOpen = new FakeConsole("other", "deposit 5");
        Build(sessionOpen, null).Run();
        _wallet.Sql("UPDATE players SET balance = 1");

        var console = Run("facu");

        Assert.Contains("failed its integrity check", console.Text);
    }

    [Fact]
    public void Balance_and_history_refuse_a_wallet_tampered_mid_session()
    {
        var console = new FakeConsole();
        var provider = Services(console, null);
        var wallet = provider.GetRequiredService<IWalletService>();
        var player = Make.Player();
        wallet.Deposit(player, Money.FromDollars(5));
        _wallet.Sql("UPDATE players SET balance = 1");

        foreach (var command in provider.GetServices<ConsoleApp.Commands.ICommand>()
                     .Where(c => c.Name is "balance" or "history" or "deposit" or "withdraw" or "bet"))
        {
            command.Execute(player, ["1"]);
        }

        Assert.Equal(5, console.Output.Count(line => line.Contains("integrity check")));
    }

    [Fact]
    public void Survives_an_unexpected_failure()
    {
        var console = new FakeConsole("facu", "facu", "deposit 5", "exit");
        var store = new FailingStore(_wallet.Store);
        Services(console, null, store).GetRequiredService<ConsoleApp.ConsoleApp>().Run();

        Assert.Equal(2, console.Output.Count(line => line.StartsWith("Something went wrong")));
    }

    [Theory]
    [InlineData("Game")]
    [InlineData("Storage:DatabasePath")]
    public void Refuses_to_start_without_required_settings(string missing)
    {
        var settings = Settings().Where(pair => !pair.Key.StartsWith(missing, StringComparison.Ordinal));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddWallet(configuration, _wallet.Folder));
    }

    private FakeConsole Run(params string[] input) => Run(null, input);

    private FakeConsole Run(FixedGame? game, params string[] input)
    {
        var console = new FakeConsole(input);
        Build(console, game).Run();
        return console;
    }

    private ConsoleApp.ConsoleApp Build(FakeConsole console, FixedGame? game) =>
        Services(console, game).GetRequiredService<ConsoleApp.ConsoleApp>();

    private ServiceProvider Services(FakeConsole console, FixedGame? game, IWalletStore? store = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(Settings()).Build();
        var services = new ServiceCollection().AddLogging().AddWallet(configuration, _wallet.Folder);
        services.AddSingleton<IConsole>(console);
        if (game is not null)
        {
            services.AddSingleton<Domain.Game.ISlotGame>(game);
        }

        if (store is not null)
        {
            services.AddSingleton(store);
        }

        return services.BuildServiceProvider();
    }

    private static Dictionary<string, string?> Settings() => new()
    {
        ["Game:MinBet"] = "1",
        ["Game:MaxBet"] = "10",
        ["Game:Tiers:0:Weight"] = "1",
        ["Game:Tiers:0:MaxMultiplier"] = "0",
        ["Storage:DatabasePath"] = "wallet.db",
        ["Storage:SigningKeyPath"] = "app/signing.key",
    };

    /// <summary>Fails on the first login and on every write.</summary>
    private sealed class FailingStore(IWalletStore inner) : IWalletStore
    {
        private int _reads;

        public Result<Account> GetOrCreate(Username username) =>
            _reads++ == 0 ? throw new IOException("disk gone") : inner.GetOrCreate(username);

        public Result<Account> Commit(Account account, IReadOnlyList<NewTransaction> transactions) =>
            throw new IOException("disk full");

        public IReadOnlyList<Transaction> GetHistory(long playerId, int count) => [];
    }
}
