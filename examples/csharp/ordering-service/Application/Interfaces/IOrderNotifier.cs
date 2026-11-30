using System.Threading;
using System.Threading.Tasks;
using Ordering.Domain.Contracts;

namespace Ordering.Application.Interfaces;

/// <summary>Use-case side effect: tell the outside world an order changed.</summary>
public interface IOrderNotifier
{
    Task OrderChangedAsync(OrderSnapshot order, CancellationToken cancellationToken);
}
