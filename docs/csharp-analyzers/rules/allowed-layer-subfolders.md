# DDD002 allowed-layer-subfolders

Allow only the configured sub-folders directly inside each layer.

ESLint counterpart: [`ddd/allowed-layer-subfolders`](../../eslint-plugin/rules/allowed-layer-subfolders.md).
Python counterpart: [DDD002](../../python-plugin/rules/allowed-layer-subfolders.md).

## Rule details

Each layer has a list of sub-folders it may contain directly (`Infrastructure/` allows any). A file in any other
sub-folder is reported on its first line. Files directly in the layer folder are not checked. Folder names
compare without case, `-`, `_` or `.`, so `UseCases/` and `use-cases/` are the same.

Examples of **incorrect** code:

```
Domain/Utils/Slug.cs                  Domain/ has no Utils/
Application/Helpers/Retry.cs          Application/ has no Helpers/
```

Examples of **correct** code:

```
Domain/Model/OrderEntity.cs
Infrastructure/Anything/PostgresAdapter.cs
Presentation/HttpServerBuilder.cs
```

## Options

None. Change the list with `ddd.layers.<layer>.subfolders` (a list, or `any`) and
`ddd.layers.<layer>.extra_subfolders`.
