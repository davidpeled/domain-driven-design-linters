using Ordering.Domain.Errors;

namespace Ordering.Domain.Model;

/// <summary>An amount in whole cents.</summary>
public readonly record struct Money
{
    public Money(long cents)
    {
        if (cents < 0)
        {
            throw new InvalidOrderException("Amounts are whole, non-negative cents.");
        }

        Cents = cents;
    }

    public long Cents { get; }

    public Money Add(Money other) => new(Cents + other.Cents);

    public Money Times(int quantity) => new(Cents * quantity);
}
