using System.Diagnostics.CodeAnalysis;
using Betty.Wallet.ConsoleApp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

[ExcludeFromCodeCoverage(Justification = "Process entry point: only wires configuration and logging.")]
internal static class Program
{
    private static int Main()
    {
        var baseDirectory = AppContext.BaseDirectory;
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(baseDirectory, "logs", "wallet-.log"),
                rollingInterval: RollingInterval.Day, shared: true)
            .CreateLogger();

        try
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(baseDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

            using var services = new ServiceCollection()
                .AddLogging(logging => logging.AddSerilog())
                .AddWallet(configuration, baseDirectory,
                    interactive: !Console.IsInputRedirected && !Console.IsOutputRedirected)
                .BuildServiceProvider();

            services.GetRequiredService<ConsoleApp>().Run();

            if (!Console.IsInputRedirected)
            {
                Console.WriteLine("Press any key to exit.");
                Console.ReadKey(intercept: true);
            }

            return 0;
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "The application could not run");
            Console.Error.WriteLine("The application could not start or had to stop. Details are in the logs folder.");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
