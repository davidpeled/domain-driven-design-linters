# DDD007 ports-types-only

Require port modules (`interfaces/` folders and `*_interface.py`) to hold types only.

ESLint counterpart: [`ddd/ports-types-only`](../../eslint-plugin/rules/ports-types-only.md).

## Rule details

A port describes a dependency; it does not implement it. In a port module, these top-level statements are
allowed:

- imports, docstrings, `__all__`, and `if TYPE_CHECKING:` blocks holding allowed statements;
- type declarations: `type X = ...`, `X: TypeAlias = ...`, `TypeVar`, `ParamSpec`, `TypeVarTuple`,
  `NewType`, and annotations without a value;
- `Protocol` and `ABC` classes whose methods are stubs (a docstring and `...`, `pass` or
  `raise NotImplementedError`) and whose attributes are annotations without values;
- data shapes: `@dataclass` classes, `TypedDict` and `NamedTuple` with fields only, no methods;
- type guards: functions returning `TypeGuard[...]` or `TypeIs[...]`.

Everything else is reported: functions, module-level values, methods with logic, and other classes
(including exceptions, which belong in `errors/`). Contracts are not ports and may hold values.

Examples of **incorrect** code:

```python
# src/ordering/domain/interfaces/clock_interface.py
DEFAULT_ZONE = "UTC"


class Clock(Protocol):
    def now(self) -> str:
        return datetime.now().isoformat()


def default_clock() -> Clock: ...
```

Examples of **correct** code:

```python
# src/ordering/domain/interfaces/clock_interface.py
from typing import Protocol


class Clock(Protocol):
    def now(self) -> str:
        """The current instant as an ISO-8601 string."""
        ...
```

## Options

```toml
[tool.ddd.rules.ports-types-only]
allow_type_guards = true
port_folders = ["interfaces"]
port_kinds = ["interface"]
```
