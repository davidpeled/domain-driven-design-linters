using System.Collections.Generic;
using System.Linq;
using Ordering.Domain.Contracts;
using Ordering.Domain.Errors;

namespace Ordering.Domain.Model;

/// <summary>The Order aggregate: the only way to create or change an order.</summary>
public sealed class Order(OrderSnapshot snapshot)
{
    public static Order Place(string orderId, string customerId, IReadOnlyList<OrderLine> lines, string placedAt)
    {
        if (lines.Count == 0)
        {
            throw new InvalidOrderException("An order needs at least one line.");
        }

        if (lines.Any(line => line.Quantity <= 0))
        {
            throw new InvalidOrderException("Quantities must be positive.");
        }

        return new Order(new OrderSnapshot(orderId, customerId, lines, OrderStatus.Placed, placedAt));
    }

    public Order Cancel() => snapshot.Status == OrderStatus.Cancelled
        ? throw new InvalidOrderException("The order is already cancelled.")
        : new Order(snapshot with { Status = OrderStatus.Cancelled });

    public Money Total() =>
        snapshot.Lines.Aggregate(new Money(0), (total, line) => total.Add(new Money(line.UnitPriceCents).Times(line.Quantity)));

    public OrderSnapshot ToSnapshot() => snapshot;
}
