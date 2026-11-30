# DDD005 service-implements-port

Require service, repository, adapter, gateway, resolver and strategy classes to implement a port from an
`Interfaces/` folder.

ESLint counterpart: [`ddd/service-implements-port`](../../eslint-plugin/rules/service-implements-port.md).
Python counterpart: [DDD005](../../python-plugin/rules/service-implements-port.md).

## Rule details

Every class, record and struct declared at namespace level in a file of one of those kinds must implement a port:
an interface (or abstract class) declared in an `Interfaces/` folder or an interface file (`IOrderRepository.cs`).
Implementing it through an abstract base class counts. Callers and the composition root then depend on the
abstraction.

Abstract classes, interfaces, enums and delegates are not checked. Static classes are: a static `OrderService`
is a dependency nobody can replace. An interface declared in the same file does not count, and neither do
framework interfaces such as `IDisposable`.

Examples of **incorrect** code:

```csharp
// Infrastructure/Runtime/SystemClockAdapter.cs
public sealed class SystemClockAdapter
{
    public DateTimeOffset Now() => DateTimeOffset.UtcNow;
}

// Application/Services/OrderService.cs
public interface IOrderServicePort { }
public sealed class OrderService : IOrderServicePort { }   // the port must live in Interfaces/
```

Examples of **correct** code:

```csharp
// Infrastructure/Runtime/SystemClockAdapter.cs
using Ordering.Domain.Interfaces;

public sealed class SystemClockAdapter(TimeProvider time) : IClock
{
    public string Now() => time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);
}
```

## Options

```ini
ddd.rules.service-implements-port.kinds = Service, Repository, Adapter, Gateway, Resolver, Strategy
ddd.rules.service-implements-port.port_folders = Interfaces   # a file under one of these folders holds ports
ddd.rules.service-implements-port.port_kinds = Interface      # a file of one of these kinds holds ports
```
