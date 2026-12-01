# eslint-plugin-domain-driven-design

[![npm](https://img.shields.io/npm/v/eslint-plugin-domain-driven-design)](https://www.npmjs.com/package/eslint-plugin-domain-driven-design)
[![CI](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/davidpeled/domain-driven-design-linters/blob/main/LICENSE)

ESLint rules that enforce Domain-Driven Design architecture boundaries.

> **Pre-1.0.** Until 1.0, a minor version may change what a rule reports or rename a setting (the
> [changelog](https://github.com/davidpeled/domain-driven-design-linters/blob/main/packages/eslint-plugin/CHANGELOG.md) says so); a patch version only fixes bugs. Rule names and codes stay the same.

## Install

```sh
npm install --save-dev eslint-plugin-domain-driven-design eslint
```

Requires ESLint 9 or 10 (flat config).

## Usage

```js
// eslint.config.js
import ddd from "eslint-plugin-domain-driven-design";
import tseslint from "typescript-eslint";

export default [
  ...tseslint.configs.recommended, // any config that parses TypeScript
  ddd.configs.recommended,
];
```

See [`examples/typescript/ordering-service`](../../examples/typescript/ordering-service) for a complete service that passes every rule.

With no settings, the rules expect this layout (any number of modules, each with its own `src/`):

```
src/
  domain/           contracts/ interfaces/ errors/ model/ events/ constants/
  application/      services/ interfaces/ policies/ strategies/ mappers/ jobs/ useCases/
  infrastructure/   any sub-folders (persistence/postgres/, security/, logging/ ...)
  presentation/     controllers/ endpoints/ middlewares/ schemas/ mappers/ views/
```

Files are classified by their kind, the last dot-separated part of the name:
`user.controller.ts` is a `controller`, `postgresUser.repository.ts` is a `repository`.
Casing is not enforced (`db.healthCheck.ts` and `db.health-check.ts` are the same kind).
Test files and anything outside the layer folders (`bootstrap/`, `main.ts`, `tests/`) are ignored.

### Settings

All rules share `settings.ddd`. Every field is optional:

```js
{
  settings: {
    ddd: {
      root: "src", // path segment(s) that contain the layer folders; "" = anywhere
      aliases: { "@/": "src/" }, // path aliases that point into the source tree
      layers: {
        presentation: { folder: "api" },                      // rename a layer folder
        application: { extraKinds: ["command", "query"] },    // add file kinds
        domain: { extraSubfolders: ["policies"] },            // add sub-folders
        infrastructure: { subfolders: ["persistence", "security"] }, // replace the list ("any" = no check)
        // presentation: false,                               // turn a layer off
      },
    },
  },
}
```

Default file kinds per layer:

| Layer          | Kinds                                                                                                               |
| -------------- | ------------------------------------------------------------------------------------------------------------------- |
| domain         | contract, interface, error, entity, valueObject, aggregate, event, constants                                        |
| application    | service, useCase, policy, strategy, mapper, job, interface, constants                                               |
| infrastructure | repository, adapter, gateway, factory, resolver, migrator, healthCheck, config, strategy, mapper, client, constants |
| presentation   | controller, router, middleware, schema, builder, mapper, view, modal, tab, constants                                |

To turn on a single rule instead of the preset:

```js
import ddd from "eslint-plugin-domain-driven-design";

export default [{ plugins: { ddd }, rules: { "ddd/file-in-correct-layer": "error" } }];
```

## Rules

<!-- Keep this table in sync with src/rules/index.ts -->

| Rule                                                                                     | Description                                                                                                          | Recommended |
| ---------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------- | ----------- |
| [`file-in-correct-layer`](../../docs/eslint-plugin/rules/file-in-correct-layer.md)       | Each file kind (`*.controller.ts`, `*.repository.ts` ...) lives in the layer that owns it                            | yes         |
| [`allowed-layer-subfolders`](../../docs/eslint-plugin/rules/allowed-layer-subfolders.md) | Only the configured sub-folders directly inside each layer                                                           | yes         |
| [`ports-types-only`](../../docs/eslint-plugin/rules/ports-types-only.md)                 | Port files (`interfaces/`, `*.interface.ts`) hold types only                                                         | yes         |
| [`no-layer-barrels`](../../docs/eslint-plugin/rules/no-layer-barrels.md)                 | No `index` barrel files inside layers                                                                                | yes         |
| [`service-implements-port`](../../docs/eslint-plugin/rules/service-implements-port.md)   | Service, repository, adapter, gateway, resolver and strategy classes implement a port                                | yes         |
| [`layer-imports`](../../docs/eslint-plugin/rules/layer-imports.md)                       | Dependencies point inward: domain imports no other layer, application only domain, presentation never infrastructure | yes         |
| [`no-framework-in-domain`](../../docs/eslint-plugin/rules/no-framework-in-domain.md)     | No third-party packages or Node built-ins in the domain, except an allow-list                                        | yes         |
| [`depend-on-ports`](../../docs/eslint-plugin/rules/depend-on-ports.md)                   | Application and presentation import ports, not concrete services, repositories or adapters                           | yes         |

## Performance

The rules only look at the file path and the top-level statements, so their cost grows with the
number of files, not with file length. On the baseline run they took about 0.1 ms per file,
which is 2 to 6% of the time ESLint spends parsing the same files. See
[bench/BASELINE.md](bench/BASELINE.md) for the full numbers.

```sh
npm run bench                                     # generated repos: 100, 1,000 and 5,000 files
npm run bench -- --sizes 2000x150 --runs 5        # <files>x<lines per file>
npm run bench -- --path ../my-service             # any real repository (all .ts/.tsx files)
npm run bench -- --budget 5 --out bench-results   # fail above 5 ms of rule time per 1,000 lines
```

The report lists, per case: files, lines, wall time, parse time, total rule time, rule time per
file and per 1,000 lines, and the time of each rule. CI runs it on every pull request (job
"Rule performance"), posts the table to the job summary and uploads it as an artifact.

## Development

```sh
npm run new-rule <rule-name>   # from the repo root or this folder
npm test
npm run build
```

`new-rule` creates:

- `src/rules/<name>.ts`: the rule, built with `createRule` (typed options and messages, docs URL)
- `tests/rules/<name>.test.ts`: a `RuleTester` suite (typescript-eslint parser, runs in Vitest)
- `docs/eslint-plugin/rules/<name>.md` (repo root): the rule's documentation page

and registers the rule in `src/rules/index.ts`. Set `meta.docs.recommended: true` to add a rule to
the `recommended` config. Rules read the layer layout with `getContextLayerInfo(context)` from `src/utils/layers.ts`.

`tests/plugin.test.ts` checks that every registered rule has a doc and a test. Rule docs live in
[`docs/eslint-plugin/rules/`](../../docs/eslint-plugin/rules) at the repo root.

## Structure

```
src/
  index.ts             Plugin entry: meta, rules, configs
  rules/index.ts       Rule registry
  configs/             Preset configs (recommended)
  utils/create-rule.ts Rule factory (RuleCreator)
  utils/settings.ts    `settings.ddd` types
  utils/layers.ts      Default layout, settings resolution, file classification
tests/
  setup-rule-tester.ts RuleTester wired to Vitest
  plugin.test.ts       Plugin shape tests
scripts/new-rule.ts    Rule generator
```

## Author and license

Created by David ([@davidpeled](https://github.com/davidpeled)). [MIT](LICENSE) licensed.
