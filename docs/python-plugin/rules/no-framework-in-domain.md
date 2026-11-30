# DDD004 no-framework-in-domain

Keep the domain framework-free: no packages or I/O modules, except an explicit allow-list.

ESLint counterpart: [`ddd/no-framework-in-domain`](../../eslint-plugin/rules/no-framework-in-domain.md).

## Rule details

The domain models the business. It should not know about HTTP, databases, ORMs, the file system or the
environment. Every import of a third-party package or a standard-library module from a file in
`domain/` is reported unless it is allowed. Relative and first-party imports are not checked here
(see [DDD003](layer-imports.md)).

This is an allow-list, so a new framework cannot slip in under a name nobody thought to list. Python
cannot model a domain without `dataclasses`, `typing` or `enum`, so these pure standard modules are
allowed by default:

`__future__`, `abc`, `collections.abc`, `dataclasses`, `datetime`, `decimal`, `enum`, `fractions`,
`functools`, `itertools`, `math`, `operator`, `re`, `typing`, `uuid`

An entry also allows its submodules (`typing` allows `typing.io`), but not its parent (`collections.abc`
does not allow `collections`).

Examples of **incorrect** code:

```python
# src/ordering/domain/model/order_entity.py
import os
import logging
from sqlalchemy.orm import Mapped
from pydantic import BaseModel
```

Examples of **correct** code:

```python
# src/ordering/domain/model/order_entity.py
from __future__ import annotations

from dataclasses import dataclass, replace
from decimal import Decimal

from ordering.domain.errors.domain_error import InvalidOrderError
from .money_value_object import Money
```

## Options

```toml
[tool.ddd.rules.no-framework-in-domain]
layers = ["domain"]                   # add "application" to keep use cases framework-free too
allow = ["typing_extensions", "attrs"] # packages the layers may import
allow_stdlib = ["json"]               # added to the default standard-library list
stdlib = ["typing", "dataclasses"]    # replaces the default standard-library list
allow_type_checking_imports = false   # true allows any import under `if TYPE_CHECKING:`
```
