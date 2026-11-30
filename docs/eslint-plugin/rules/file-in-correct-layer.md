# ddd/file-in-correct-layer

Require each file kind to live in the layer that owns it.

## Rule details

A file's kind is the last dot-separated part of its name before the extension:
`user.controller.ts` is a `controller`, `postgresUser.repository.ts` is a `repository`.
Each layer owns a list of kinds; a file whose kind is owned by a different layer is reported.
Kind matching ignores case, `-` and `_`, so `db.healthCheck.ts` and `db.health-check.ts` are the same kind.

Files without a kind, files whose kind no layer owns, files outside the layer folders, and
test files (`*.spec.*`, `*.test.*`, `__tests__/`) are ignored.

| Layer          | Default kinds                                                                                                       |
| -------------- | ------------------------------------------------------------------------------------------------------------------- |
| domain         | contract, interface, error, entity, valueObject, aggregate, event, constants                                        |
| application    | service, useCase, policy, strategy, mapper, job, interface, constants                                               |
| infrastructure | repository, adapter, gateway, factory, resolver, migrator, healthCheck, config, strategy, mapper, client, constants |
| presentation   | controller, router, middleware, schema, builder, mapper, view, modal, tab, constants                                |

A kind listed in several layers (`strategy`, `mapper`, `interface`, `constants`) is allowed in any of them.

Examples of **incorrect** code (by file path):

```
src/application/controllers/user.controller.ts   # controller belongs in presentation/
src/domain/postgresUser.repository.ts            # repository belongs in infrastructure/
```

Examples of **correct** code:

```
src/presentation/controllers/user.controller.ts
src/infrastructure/persistence/postgres/postgresUser.repository.ts
src/application/strategies/basicAuthentication.strategy.ts
src/infrastructure/access/openAccess.strategy.ts
```

## Options

None. The layout comes from the shared `settings.ddd` (see the package README):

```js
settings: {
  ddd: {
    root: "src",
    layers: {
      presentation: { folder: "api" },                  // rename a layer folder
      application: { extraKinds: ["command", "query"] }, // add kinds
      domain: { kinds: ["entity", "valueObject"] },      // replace kinds
    },
  },
},
```
