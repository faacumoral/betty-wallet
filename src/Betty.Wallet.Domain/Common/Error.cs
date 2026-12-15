namespace Betty.Wallet.Domain.Common;

public enum ErrorCode
{
    InvalidAmount,
    InvalidUsername,
    InsufficientFunds,
    BetOutOfRange,
    ConcurrentModification,
    IntegrityViolation,
}

public sealed record Error(ErrorCode Code, string Message);
