# DDD002 allowed-layer-subfolders

Allow only the configured sub-folders directly inside each layer.

ESLint counterpart: [`ddd/allowed-layer-subfolders`](../../eslint-plugin/rules/allowed-layer-subfolders.md).

## Rule details

Each layer has a list of sub-folders it may contain directly (`infrastructure/` allows any). A module in
any other sub-folder is reported at line 1. Modules directly in the layer folder are not checked. Folder
names compare without case, `-` or `_`, so `use_cases/` and `useCases/` are the same.

Examples of **incorrect** code:

```
src/ordering/domain/utils/slug.py           domain/ has no utils/
src/ordering/application/helpers/x.py       application/ has no helpers/
```

Examples of **correct** code:

```
src/ordering/domain/model/order_entity.py
src/ordering/infrastructure/anything/postgres_adapter.py
src/ordering/presentation/http_server_builder.py
```

## Options

None. Change the list with `[tool.ddd.layers.<layer>]` `subfolders` (a list, or `"any"`) and
`extra_subfolders`.
