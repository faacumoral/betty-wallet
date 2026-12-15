using Betty.Wallet.Domain.Common;

namespace Betty.Wallet.Domain.Players;

/// <summary>A player's wallet as read from storage. <see cref="Version"/> changes on every write.</summary>
public sealed record Account(long PlayerId, Username Username, Money Balance, long Version);
