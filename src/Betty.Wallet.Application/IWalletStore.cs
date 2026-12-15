using Betty.Wallet.Domain.Common;
using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.Application;

public interface IWalletStore
{
    /// <summary>Loads the player's account, creating it with a zero balance the first time.</summary>
    Result<Account> GetOrCreate(Username username);

    /// <summary>
    /// Records all the movements and the resulting balance atomically: either everything is saved or nothing is.
    /// Fails if the account changed since <paramref name="account"/> was read.
    /// </summary>
    Result<Account> Commit(Account account, IReadOnlyList<NewTransaction> transactions);

    /// <summary>Latest movements, newest first.</summary>
    IReadOnlyList<Transaction> GetHistory(long playerId, int count);
}
