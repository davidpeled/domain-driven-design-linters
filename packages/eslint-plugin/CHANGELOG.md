# eslint-plugin-domain-driven-design

## 0.1.3

### Patch Changes

- 1100c8b: Raise the `@typescript-eslint/utils` dependency to `^8.77.0`.

## 0.1.2

### Patch Changes

- 5950392: Raise the `@typescript-eslint/utils` dependency to `^8.76.0`.

## 0.1.1

### Patch Changes

- f84959d: Bump `@typescript-eslint/utils` to ^8.75.0.

## 0.1.0

### Minor Changes

- c26c7b0: Add the dependency-direction rules `layer-imports`, `no-framework-in-domain` and `depend-on-ports` to the `recommended` preset, and a `settings.ddd.aliases` setting for path aliases.
- c26c7b0: Add the first rules: `file-in-correct-layer`, `allowed-layer-subfolders`, `ports-types-only`, `no-layer-barrels` and `service-implements-port`, all in the `recommended` preset and configured through `settings.ddd`.

### Patch Changes

- c26c7b0: Rule docs moved to `docs/eslint-plugin/rules/` at the repo root and are no longer shipped in the npm package; each rule's `docs.url` points to the new location.
- c26c7b0: Publish the plugin to npm as `eslint-plugin-domain-driven-design`, with rule docs linked to the GitHub repository.
