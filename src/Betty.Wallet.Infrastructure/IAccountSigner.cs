using Betty.Wallet.Domain.Players;

namespace Betty.Wallet.Infrastructure;

public interface IAccountSigner
{
    byte[] Sign(Account account);

    bool Verify(Account account, byte[] signature);
}
