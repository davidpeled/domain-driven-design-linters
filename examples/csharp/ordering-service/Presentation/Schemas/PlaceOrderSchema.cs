using System.Collections.Generic;
using System.Linq;
using Ordering.Domain.Contracts;
using Ordering.Domain.Errors;

namespace Ordering.Presentation.Schemas;

/// <summary>The request body as it arrives: every field optional, validated before it reaches a use case.</summary>
public sealed record PlaceOrderBody(string? CustomerId, IReadOnlyList<PlaceOrderLineBody>? Lines);

public sealed record PlaceOrderLineBody(string? Sku, int? Quantity, long? UnitPriceCents);

public static class PlaceOrderSchema
{
    public static PlaceOrderRequest Parse(PlaceOrderBody? body)
    {
        if (body?.CustomerId is not { Length: > 0 } customerId || body.Lines is null)
        {
            throw new InvalidOrderException("Expected { customerId: string, lines: [...] }.");
        }

        return new PlaceOrderRequest(customerId, body.Lines.Select(ParseLine).ToList());
    }

    private static OrderLine ParseLine(PlaceOrderLineBody line) =>
        line is { Sku: { Length: > 0 } sku, Quantity: { } quantity, UnitPriceCents: { } price }
            ? new OrderLine(sku, quantity, price)
            : throw new InvalidOrderException("A line needs sku (string), quantity and unitPriceCents (integers).");
}
