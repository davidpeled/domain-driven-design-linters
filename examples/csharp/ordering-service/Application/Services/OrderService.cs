using System.Threading;
using System.Threading.Tasks;
using Ordering.Application.Interfaces;
using Ordering.Application.Policies;
using Ordering.Domain.Contracts;
using Ordering.Domain.Errors;
using Ordering.Domain.Interfaces;
using Ordering.Domain.Model;

namespace Ordering.Application.Services;

public sealed class OrderService(
    IOrderRepository orders,
    IOrderNotifier notifier,
    IClock clock,
    IIdGenerator ids) : IOrderService
{
    public Task<OrderSnapshot> PlaceAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        OrderSizePolicy.Check(request);
        var order = Order.Place(ids.Next(), request.CustomerId, request.Lines, clock.Now());
        return CommitAsync(order, cancellationToken);
    }

    public async Task<OrderSnapshot> CancelAsync(string orderId, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(orderId, cancellationToken).ConfigureAwait(false);
        return await CommitAsync(order.Cancel(), cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrderSnapshot> GetAsync(string orderId, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(orderId, cancellationToken).ConfigureAwait(false);
        return order.ToSnapshot();
    }

    private async Task<Order> LoadAsync(string orderId, CancellationToken cancellationToken)
    {
        var snapshot = await orders.FindByIdAsync(orderId, cancellationToken).ConfigureAwait(false);
        return snapshot is null ? throw new OrderNotFoundException(orderId) : new Order(snapshot);
    }

    private async Task<OrderSnapshot> CommitAsync(Order order, CancellationToken cancellationToken)
    {
        var snapshot = order.ToSnapshot();
        await orders.SaveAsync(snapshot, cancellationToken).ConfigureAwait(false);
        await notifier.OrderChangedAsync(snapshot, cancellationToken).ConfigureAwait(false);
        return snapshot;
    }
}
