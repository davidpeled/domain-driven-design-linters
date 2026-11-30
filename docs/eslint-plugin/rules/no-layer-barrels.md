# ddd/no-layer-barrels

Disallow `index` barrel files inside layer folders.

## Rule details

Barrel files (`index.ts` that re-export a folder) hide which file a symbol comes from, blur
layer boundaries and are a common source of import cycles. Import from the file directly.
A module's public `src/index.ts` sits outside the layers and is allowed.

Examples of **incorrect** code (by file path):

```
src/domain/index.ts
src/application/services/index.ts
```

Examples of **correct** code:

```
src/index.ts
```

## Options

None.
