using Betty.Wallet.Domain.Common;

namespace Betty.Wallet.Domain.Players;

public enum TransactionType
{
    Deposit,
    Withdrawal,
    Bet,
    Win,
}

/// <summary>A movement to be recorded. The amount is always positive; the type gives the direction.</summary>
public sealed record NewTransaction(TransactionType Type, Money Amount)
{
    public Money SignedAmount => Type is TransactionType.Deposit or TransactionType.Win
        ? Amount
        : Money.Zero - Amount;
}

public sealed record Transaction(TransactionType Type, Money Amount, Money BalanceAfter, DateTimeOffset CreatedAt);
