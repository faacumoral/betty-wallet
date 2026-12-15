using System.Globalization;

namespace Betty.Wallet.Domain.Common;

/// <summary>An amount of dollars held as a whole number of cents, so it can never carry rounding errors.</summary>
public readonly record struct Money(long Cents) : IComparable<Money>
{
    /// <summary>Largest amount a player can type. Keeps the arithmetic far away from overflow.</summary>
    public const long MaxInputCents = 100_000_000_000;

    public static Money Zero => default;

    public bool IsWholeDollars => Cents % 100 == 0;

    public static Money FromDollars(long dollars) => new(checked(dollars * 100));

    /// <summary>Parses a positive amount with at most two decimals, using a dot as decimal separator.</summary>
    public static bool TryParse(string? text, out Money money)
    {
        money = Zero;
        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var dollars)
            || dollars <= 0
            || dollars > MaxInputCents / 100m
            || decimal.Round(dollars, 2) != dollars)
        {
            return false;
        }

        money = new Money((long)(dollars * 100));
        return true;
    }

    public int CompareTo(Money other) => Cents.CompareTo(other.Cents);

    public static Money operator +(Money left, Money right) => new(checked(left.Cents + right.Cents));

    public static Money operator -(Money left, Money right) => new(checked(left.Cents - right.Cents));

    public static bool operator <(Money left, Money right) => left.Cents < right.Cents;

    public static bool operator >(Money left, Money right) => left.Cents > right.Cents;

    public static bool operator <=(Money left, Money right) => left.Cents <= right.Cents;

    public static bool operator >=(Money left, Money right) => left.Cents >= right.Cents;

    public override string ToString() => "$" + (Cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
}
