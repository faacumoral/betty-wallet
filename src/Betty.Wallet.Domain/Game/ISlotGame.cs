using Betty.Wallet.Domain.Common;

namespace Betty.Wallet.Domain.Game;

public interface ISlotGame
{
    /// <summary>Checks the bet against the game rules; returns the accepted bet.</summary>
    Result<Money> ValidateBet(Money bet);

    /// <summary>Plays one independent round and returns the win amount (zero on a loss).</summary>
    Money Spin(Money bet);
}
