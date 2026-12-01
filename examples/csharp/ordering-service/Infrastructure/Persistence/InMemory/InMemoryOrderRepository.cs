using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Ordering.Domain.Contracts;
using Ordering.Domain.Interfaces;

namespace Ordering.Infrastructure.Persistence.InMemory;

public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<string, OrderSnapshot> _orders = new();

    public Task<OrderSnapshot?> FindByIdAsync(string orderId, CancellationToken cancellationToken) =>
        Task.FromResult(_orders.TryGetValue(orderId, out var order) ? order : null);

    public Task SaveAsync(OrderSnapshot order, CancellationToken cancellationToken)
    {
        _orders[order.Id] = order;
        return Task.CompletedTask;
    }
}
