using System.Threading;
using System.Threading.Tasks;
using Ordering.Application.Interfaces;
using Ordering.Domain.Contracts;
using Ordering.Presentation.Schemas;

namespace Ordering.Presentation.Controllers;

/// <summary>Translates HTTP input into use-case calls. No business rules here.</summary>
public sealed class OrderController(IOrderService orders)
{
    public Task<OrderSnapshot> PlaceAsync(PlaceOrderBody? body, CancellationToken cancellationToken) =>
        orders.PlaceAsync(PlaceOrderSchema.Parse(body), cancellationToken);

    public Task<OrderSnapshot> GetAsync(string orderId, CancellationToken cancellationToken) =>
        orders.GetAsync(orderId, cancellationToken);

    public Task<OrderSnapshot> CancelAsync(string orderId, CancellationToken cancellationToken) =>
        orders.CancelAsync(orderId, cancellationToken);
}
