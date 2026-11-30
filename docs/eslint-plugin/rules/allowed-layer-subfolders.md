# ddd/allowed-layer-subfolders

Only allow the configured sub-folders directly inside each layer folder.

## Rule details

Every file is checked against the first folder below its layer folder. Files directly in the
layer folder are always allowed. Deeper nesting below an allowed folder is not checked.

| Layer          | Default sub-folders                                                 |
| -------------- | ------------------------------------------------------------------- |
| domain         | contracts, interfaces, errors, model, events, constants             |
| application    | services, interfaces, policies, strategies, mappers, jobs, useCases |
| infrastructure | any (adapters are grouped by technology)                            |
| presentation   | controllers, endpoints, middlewares, schemas, mappers, views        |

Folder names compare without case, `-` or `_`, so `use-cases/` matches `useCases`.

Examples of **incorrect** code (by file path):

```
src/domain/utils/slug.ts                          # utils/ is not a domain folder
src/application/controllers/user.controller.ts    # controllers/ is not an application folder
```

Examples of **correct** code:

```
src/domain/contracts/user.contract.ts
src/infrastructure/persistence/postgres/postgresUser.repository.ts
```

## Options

None. Change the folders in `settings.ddd.layers.<layer>`: `subfolders` (replace the list, or
`"any"`) and `extraSubfolders` (add to the defaults).
