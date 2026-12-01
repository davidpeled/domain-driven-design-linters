using System.Collections.Generic;

namespace Ordering.Domain.Contracts;

// Data shapes that cross layer boundaries.

public enum OrderStatus
{
    Placed,
    Cancelled,
}

public sealed record OrderLine(string Sku, int Quantity, long UnitPriceCents);

public sealed record OrderSnapshot(
    string Id,
    string CustomerId,
    IReadOnlyList<OrderLine> Lines,
    OrderStatus Status,
    string PlacedAt);

public sealed record PlaceOrderRequest(string CustomerId, IReadOnlyList<OrderLine> Lines);
