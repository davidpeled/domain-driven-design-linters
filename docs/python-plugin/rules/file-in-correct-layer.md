# DDD001 file-in-correct-layer

Require each file kind (the `kind` in `name_kind.py`) to live in the layer that owns it.

ESLint counterpart: [`ddd/file-in-correct-layer`](../../eslint-plugin/rules/file-in-correct-layer.md).

## Rule details

A file's kind is the longest known kind at the end of its module name, after an underscore:
`order_controller.py` is a `controller`, `money_value_object.py` a `value_object`. Each kind belongs to
one or more layers (see the defaults in the [package README](../../../packages/python-plugin/README.md)). A
file whose kind belongs to a different layer is reported at line 1. Files with no known kind are never
reported.

Examples of **incorrect** code:

```
src/ordering/application/order_controller.py          controller belongs in presentation/
src/ordering/domain/model/postgres_order_repository.py repository belongs in infrastructure/
```

Examples of **correct** code:

```
src/ordering/presentation/controllers/order_controller.py
src/ordering/infrastructure/persistence/postgres_order_repository.py
src/ordering/domain/model/order.py                     no kind: not checked
```

## Options

None. Change which layer owns a kind with `[tool.ddd.layers.<layer>]` `kinds` / `extra_kinds`.
