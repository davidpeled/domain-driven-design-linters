using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Ordering.Application.Interfaces;
using Ordering.Domain.Contracts;

namespace Ordering.Infrastructure.Notifications;

public sealed partial class LoggingOrderNotifierAdapter(ILogger<LoggingOrderNotifierAdapter> logger) : IOrderNotifier
{
    public Task OrderChangedAsync(OrderSnapshot order, CancellationToken cancellationToken)
    {
        LogOrderChanged(logger, order.Id, order.Status);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "order {OrderId} is {Status}")]
    private static partial void LogOrderChanged(ILogger logger, string orderId, OrderStatus status);
}
