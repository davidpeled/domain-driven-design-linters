# DDD003 layer-imports

Enforce the dependency direction between layers: dependencies point inward, toward the domain.

ESLint counterpart: [`ddd/layer-imports`](../../eslint-plugin/rules/layer-imports.md).

## Rule details

| Layer          | May import                                                   |
| -------------- | ------------------------------------------------------------ |
| domain         | domain                                                       |
| application    | application, domain                                          |
| infrastructure | infrastructure, domain, `application/interfaces` (its ports) |
| presentation   | presentation, application, domain                            |

Relative imports and absolute imports of first-party packages are resolved to files and classified.
Imports inside functions and under `if TYPE_CHECKING:` count too: a type annotation still couples the
code to the module. Code outside the layers (`bootstrap/`, `__main__.py`) is not checked; it is where the
layers are wired together.

Examples of **incorrect** code:

```python
# src/ordering/domain/model/order_entity.py
from ordering.infrastructure.persistence.postgres_order_repository import PostgresOrderRepository

# src/ordering/presentation/controllers/order_controller.py
from ordering.infrastructure.config.environment_config import read_environment_config

# src/ordering/infrastructure/notifications/email_adapter.py
from ordering.application.services.order_service import DefaultOrderService
```

Examples of **correct** code:

```python
# src/ordering/application/services/order_service.py
from ordering.domain.interfaces.order_repository_interface import OrderRepository

# src/ordering/infrastructure/notifications/email_adapter.py
from ordering.application.interfaces.order_notifier_interface import OrderNotifier
```

## Options

```toml
[tool.ddd.rules.layer-imports]
ignore_type_checking_imports = false  # true skips imports under `if TYPE_CHECKING:`

[tool.ddd.rules.layer-imports.allow]  # replaces the defaults for the layers given
domain = ["domain", "application/interfaces"]
```

An `allow` entry is a layer name, or `layer/folder` to allow only one sub-folder of that layer. Layers
missing from the map are not checked.
