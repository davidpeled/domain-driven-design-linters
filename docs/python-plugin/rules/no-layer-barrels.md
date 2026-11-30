# DDD008 no-layer-barrels

Disallow imports and re-exports in `__init__.py` files inside a layer.

ESLint counterpart: [`ddd/no-layer-barrels`](../../eslint-plugin/rules/no-layer-barrels.md).

## Rule details

Python needs `__init__.py` for regular packages, so the rule does not ban the file; it bans what makes it
a barrel. An `__init__.py` inside a layer may not import anything (`from __future__` aside), so imports
show where a symbol lives and import cycles are harder to create. Each import is reported.

Examples of **incorrect** code:

```python
# src/ordering/domain/__init__.py
from .interfaces.order_repository_interface import OrderRepository
from .model.order_entity import Order

__all__ = ["Order", "OrderRepository"]
```

Examples of **correct** code:

```python
# src/ordering/domain/__init__.py
"""The ordering domain."""
```

A package `__init__.py` outside the layers (`src/ordering/__init__.py`) is not checked.

## Options

None.
