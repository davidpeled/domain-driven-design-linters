using System.Threading;
using System.Threading.Tasks;
using Ordering.Domain.Contracts;

namespace Ordering.Domain.Interfaces;

public interface IOrderRepository
{
    Task<OrderSnapshot?> FindByIdAsync(string orderId, CancellationToken cancellationToken);

    Task SaveAsync(OrderSnapshot order, CancellationToken cancellationToken);
}
