# DDD007 ports-types-only

Require port files (`Interfaces/` folders and interface files) to hold types only.

ESLint counterpart: [`ddd/ports-types-only`](../../eslint-plugin/rules/ports-types-only.md). Python counterpart:
[DDD007](../../python-plugin/rules/ports-types-only.md).

## Rule details

A port describes a dependency; it does not implement it. A port file is any file in an `Interfaces/` folder, or an
interface file (`IOrderRepository.cs`) anywhere in a layer. It may contain:

- `using` directives and namespaces;
- interfaces whose members have no body, including `static abstract` members and events;
- abstract classes whose members are abstract;
- delegates;
- data shapes: records, classes and structs with auto-properties (initializers allowed), instance fields and
  positional record parameters, and no methods.

Everything else is reported: default interface implementations, methods, constructors, operators and accessors
with a body, constants and static fields, enums (a set of values: they belong in `Contracts/`) and top-level
statements. Contracts are not ports and may hold values and helpers. TS and Python allow type guards; C# has no
type guards, so there is no `allow_type_guards` option.

Examples of **incorrect** code:

```csharp
// Domain/Interfaces/IClock.cs
public interface IClock
{
    const string DefaultZone = "UTC";

    string Now() => DateTimeOffset.UtcNow.ToString("O");
}

public enum ClockKind { System, Fixed }
```

Examples of **correct** code:

```csharp
// Domain/Interfaces/IOrderRepository.cs
public interface IOrderRepository
{
    Task<OrderSnapshot?> FindByIdAsync(string orderId, CancellationToken cancellationToken);
}

public sealed record OrderPage(IReadOnlyList<OrderSnapshot> Items, string? Cursor);
```

## Options

```ini
ddd.rules.ports-types-only.port_folders = Interfaces
ddd.rules.ports-types-only.port_kinds = Interface
```
