// expect: DDD006
// The controller depends on the concrete service instead of its port.
using Ordering.Application.Services;

namespace Ordering.Presentation.Controllers;

public sealed class OrderController(OrderService orders)
{
    public string Get(string orderId) => orders.Get(orderId);
}
