# DDD006 depend-on-ports

Require application and presentation code to import ports, not concrete services, repositories or
adapters.

ESLint counterpart: [`ddd/depend-on-ports`](../../eslint-plugin/rules/depend-on-ports.md).

## Rule details

A module in `application/` or `presentation/` may not import a module whose kind is `service`,
`repository`, `adapter`, `gateway`, `resolver` or `strategy`, even under `if TYPE_CHECKING:`. It imports
the port (a Protocol from an `interfaces/` module) and receives the implementation from the composition
root. Together with [DDD005](service-implements-port.md), every dependency between those classes goes
through a port.

Examples of **incorrect** code:

```python
# src/ordering/presentation/controllers/order_controller.py
from ordering.application.services.order_service import DefaultOrderService

# src/ordering/application/services/order_service.py
from .pricing_service import DefaultPricingService
```

Examples of **correct** code:

```python
# src/ordering/presentation/controllers/order_controller.py
from ordering.application.interfaces.order_service_interface import OrderService

# src/ordering/bootstrap/composition_root.py (outside the layers: the one place that knows implementations)
from ordering.application.services.order_service import DefaultOrderService
```

## Options

```toml
[tool.ddd.rules.depend-on-ports]
layers = ["application", "presentation"]
kinds = ["service", "repository", "adapter", "gateway", "resolver", "strategy"]
```
