using System.Text.RegularExpressions;
using Betty.Wallet.Domain.Common;

namespace Betty.Wallet.Domain.Players;

/// <summary>A case-insensitive player name, stored in lower case.</summary>
public sealed partial record Username
{
    private Username(string value) => Value = value;

    public string Value { get; }

    public static Result<Username> Create(string? text)
    {
        var value = text?.Trim().ToLowerInvariant() ?? string.Empty;

        // "exit" leaves the application from the username prompt, so nobody can own it.
        return Pattern().IsMatch(value) && value != "exit"
            ? new Username(value)
            : new Error(ErrorCode.InvalidUsername, "A username has 3 to 20 letters or digits and cannot be \"exit\".");
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"\A[a-z0-9]{3,20}\z")]
    private static partial Regex Pattern();
}
