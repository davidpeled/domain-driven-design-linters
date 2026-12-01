using System.Threading;
using System.Threading.Tasks;
using Ordering.Domain.Contracts;

namespace Ordering.Application.Interfaces;

public interface IOrderService
{
    Task<OrderSnapshot> PlaceAsync(PlaceOrderRequest request, CancellationToken cancellationToken);

    Task<OrderSnapshot> CancelAsync(string orderId, CancellationToken cancellationToken);

    Task<OrderSnapshot> GetAsync(string orderId, CancellationToken cancellationToken);
}
