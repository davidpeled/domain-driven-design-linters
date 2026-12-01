using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Ordering.Application.Interfaces;
using Ordering.Application.Services;
using Ordering.Infrastructure.Config;
using Ordering.Infrastructure.Notifications;
using Ordering.Infrastructure.Persistence.InMemory;
using Ordering.Infrastructure.Runtime;
using Ordering.Presentation.Controllers;

namespace Ordering.Bootstrap;

/// <summary>The only place that knows the concrete classes: it builds the adapters and injects them as ports.</summary>
public static class CompositionRoot
{
    public static (EnvironmentConfig Config, OrderController Controller) Compose(ILoggerFactory logging)
    {
        var environment = Environment.GetEnvironmentVariables()
            .Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string?)entry.Value);
        IOrderService orders = new OrderService(
            new InMemoryOrderRepository(),
            new LoggingOrderNotifierAdapter(logging.CreateLogger<LoggingOrderNotifierAdapter>()),
            new SystemClockAdapter(TimeProvider.System),
            new GuidIdGeneratorAdapter());
        return (EnvironmentConfig.Read(environment.AsReadOnly()), new OrderController(orders));
    }
}
