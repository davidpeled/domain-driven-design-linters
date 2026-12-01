using Ordering.Domain.Contracts;
using Ordering.Domain.Errors;

namespace Ordering.Application.Policies;

public static class OrderSizePolicy
{
    public const int MaxLinesPerOrder = 50;

    public static void Check(PlaceOrderRequest request)
    {
        if (request.Lines.Count > MaxLinesPerOrder)
        {
            throw new InvalidOrderException($"An order can have at most {MaxLinesPerOrder} lines.");
        }
    }
}
