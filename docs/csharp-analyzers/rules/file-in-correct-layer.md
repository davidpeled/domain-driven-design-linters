# DDD001 file-in-correct-layer

Require each file kind (the `Kind` in `NameKind.cs`) to live in the layer that owns it.

ESLint counterpart: [`ddd/file-in-correct-layer`](../../eslint-plugin/rules/file-in-correct-layer.md). Python
counterpart: [DDD001](../../python-plugin/rules/file-in-correct-layer.md).

## Rule details

A file's kind is the longest known kind made of the last PascalCase words of its name: `OrderController.cs` is a
`Controller`, `MoneyValueObject.cs` a `ValueObject`, `OrderNotFoundException.cs` an `Exception`. A name that
starts with `I` and a capital (`IOrderRepository.cs`) is an `Interface`. Only the part before the first dot
counts, so `OrderService.Logging.cs` is a `Service`. Each kind belongs to one or more layers (see the defaults in
the [package README](../../../packages/csharp-analyzers/README.md)). A file whose kind belongs to a different
layer is reported on its first line. Files with no known kind are never reported.

Examples of **incorrect** code:

```
Application/OrderController.cs                   Controller belongs in Presentation/
Domain/Model/PostgresOrderRepository.cs          Repository belongs in Infrastructure/
Presentation/Views/IOrderView.cs                 Interface belongs in Domain/ or Application/
```

Examples of **correct** code:

```
Presentation/Controllers/OrderController.cs
Infrastructure/Persistence/PostgresOrderRepository.cs
Domain/Model/Order.cs                            no kind: not checked
```

## Options

None. Change which layer owns a kind with `ddd.layers.<layer>.kinds` / `extra_kinds`, and the interface prefix
with `ddd.interface_prefix`.
