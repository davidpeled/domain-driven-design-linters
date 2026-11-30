# DDD005 service-implements-port

Require service, repository, adapter, gateway, resolver and strategy classes to subclass a port imported
from an `interfaces/` module.

ESLint counterpart: [`ddd/service-implements-port`](../../eslint-plugin/rules/service-implements-port.md).

## Rule details

Every top-level class in a module of one of those kinds must subclass a port: a class imported from a
module in an `interfaces/` folder or named `*_interface.py`. Callers and the composition root then depend
on the abstraction.

`typing.Protocol` is structural, so Python does not require the subclass. This rule does: the dependency is
visible in the code, and mypy or Pyright check the implementation against the port where the class is
defined instead of at the first call site. Subclassing a Protocol does not make the class a protocol.

Classes that are themselves abstract (subclassing `Protocol` or `ABC`, or with `metaclass=ABCMeta`) are not
checked. `object` and `Generic[...]` do not count as bases. A port defined in the same module does not
count.

Examples of **incorrect** code:

```python
# src/ordering/infrastructure/system/system_clock_adapter.py
class SystemClockAdapter:
    def now(self) -> str: ...


# src/ordering/application/services/order_service.py
class OrderServicePort(Protocol): ...

class DefaultOrderService(OrderServicePort): ...  # the port must live in interfaces/
```

Examples of **correct** code:

```python
# src/ordering/infrastructure/system/system_clock_adapter.py
from ordering.domain.interfaces.clock_interface import Clock


class SystemClockAdapter(Clock):
    def now(self) -> str: ...
```

`from ..interfaces import clock_interface` with `class X(clock_interface.Clock)` and
`Repository[Order]` bases work too.

## Options

```toml
[tool.ddd.rules.service-implements-port]
kinds = ["service", "repository", "adapter", "gateway", "resolver", "strategy"]
port_folders = ["interfaces"]   # a module under one of these folders holds ports
port_kinds = ["interface"]      # a module of one of these kinds holds ports
```
