using Ordering.Application.Interfaces;

namespace Ordering.Application.Services;

public sealed class OrderService(IOrderRepository orders) : IOrderService
{
    public string Get(string orderId) => orders.FindOrThrow(orderId);
}
