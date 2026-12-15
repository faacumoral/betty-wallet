using Betty.Wallet.Application;
using Betty.Wallet.ConsoleApp.Commands;
using Betty.Wallet.ConsoleApp.Input;
using Betty.Wallet.Domain.Game;
using Betty.Wallet.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Betty.Wallet.ConsoleApp;

public static class ServiceRegistration
{
    /// <summary>The composition root: the only place that knows the concrete implementations.</summary>
    public static IServiceCollection AddWallet(
        this IServiceCollection services, IConfiguration configuration, string baseDirectory, bool interactive = false)
    {
        var game = configuration.GetSection("Game").Get<GameOptions>()
            ?? throw new InvalidOperationException("The 'Game' configuration section is missing.");
        game.Validate();

        string Resolve(string key) => Path.GetFullPath(
            configuration[key] ?? throw new InvalidOperationException($"The '{key}' setting is missing."),
            baseDirectory);

        var databasePath = Resolve("Storage:DatabasePath");
        var keyPath = Resolve("Storage:SigningKeyPath");

        services.AddSingleton(game);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IRandomSource, SystemRandomSource>();
        services.AddSingleton<ISlotGame, SlotGame>();
        services.AddSingleton<IAccountSigner>(_ => new HmacAccountSigner(SigningKeyFile.LoadOrCreate(keyPath)));
        services.AddSingleton<IWalletStore>(provider => new SqliteWalletStore(
            databasePath,
            provider.GetRequiredService<IAccountSigner>(),
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<WalletService>();
        services.AddSingleton<IWalletService>(provider => new LoggingWalletService(
            provider.GetRequiredService<WalletService>(),
            provider.GetRequiredService<ILogger<LoggingWalletService>>()));

        services.AddSingleton<IConsole, SystemConsole>();
        services.AddSingleton<ICommand, DepositCommand>();
        services.AddSingleton<ICommand, WithdrawCommand>();
        services.AddSingleton<ICommand, BetCommand>();
        services.AddSingleton<ICommand, BalanceCommand>();
        services.AddSingleton<ICommand, HistoryCommand>();
        services.AddSingleton<ICommand, LogoutCommand>();
        services.AddSingleton<ICommand, ExitCommand>();
        services.AddSingleton<ITerminal, SystemTerminal>();
        services.AddSingleton<IActionReader>(provider => interactive
            ? new MenuActionReader(provider.GetRequiredService<ITerminal>())
            : new LineActionReader(provider.GetRequiredService<IConsole>()));
        services.AddSingleton<ConsoleApp>();

        return services;
    }
}
