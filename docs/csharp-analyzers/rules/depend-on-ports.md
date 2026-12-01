# DDD006 depend-on-ports

Require application and presentation code to depend on ports, not on concrete services, repositories or
adapters.

ESLint counterpart: [`ddd/depend-on-ports`](../../eslint-plugin/rules/depend-on-ports.md). Python counterpart:
[DDD006](../../python-plugin/rules/depend-on-ports.md).

## Rule details

A file in `Application/` or `Presentation/` may not name a concrete class, record or struct whose kind is
`Service`, `Repository`, `Adapter`, `Gateway`, `Resolver` or `Strategy`, in a constructor parameter, a field, a
`new` expression, a static call or a `using static`. It depends on the port (an interface from an `Interfaces/`
folder) and receives the implementation from the composition root. Together with
[DDD005](service-implements-port.md), every dependency between those classes goes through a port.

The rule uses type information: interfaces and abstract classes are never reported, whatever their file is
called. Each type is reported once per file.

Examples of **incorrect** code:

```csharp
// Presentation/Controllers/OrderController.cs
using Ordering.Application.Services;

public sealed class OrderController(OrderService orders) { }

// Application/Services/OrderService.cs
private readonly PricingService _pricing = new();
```

Examples of **correct** code:

```csharp
// Presentation/Controllers/OrderController.cs
using Ordering.Application.Interfaces;

public sealed class OrderController(IOrderService orders) { }

// Bootstrap/CompositionRoot.cs (outside the layers: the one place that knows implementations)
IOrderService orders = new OrderService(new InMemoryOrderRepository(), ...);
```

## Options

```ini
ddd.rules.depend-on-ports.layers = application, presentation
ddd.rules.depend-on-ports.kinds = Service, Repository, Adapter, Gateway, Resolver, Strategy
```
