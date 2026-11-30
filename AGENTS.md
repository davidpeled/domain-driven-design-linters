# DDD Linters

npm workspaces monorepo of linting packages that enforce Domain-Driven Design architecture.
First package: `packages/eslint-plugin` (ESLint flat-config plugin, TypeScript, ESM).
Design and decisions: `docs/architecture/eslint-plugin.md`. Read it before changing a rule's behavior.

## Layout

| Path                                               | What                                                                              |
| -------------------------------------------------- | --------------------------------------------------------------------------------- |
| `packages/eslint-plugin/src/rules/`                | One file per rule, registered in `src/rules/index.ts`                             |
| `packages/eslint-plugin/src/utils/layers.ts`       | Default layer layout, `settings.ddd` resolution, file classification              |
| `packages/eslint-plugin/tests/rules/`              | One RuleTester suite per rule                                                     |
| `docs/eslint-plugin/rules/`                        | One doc page per rule                                                             |
| `packages/eslint-plugin/bench/`                    | Rule benchmark and its baseline                                                   |
| `docs/architecture/`                               | Design docs                                                                       |
| `examples/typescript/ordering-service/`            | Example DDD service that must pass every rule (test fixture and reference layout) |
| `examples/typescript/ordering-service-violations/` | One file per rule that breaks it, headed `// expect: ddd/<rule>`                  |
| `scripts/`                                         | Repo-level gates: licenses, package size                                          |

## Rules when editing this repo

- `npm run check` must pass before you finish: build, package size, format, lint (zero warnings), typecheck, tests with coverage thresholds.
- Add rules with `npm run new-rule <kebab-name>`, then fill in the rule, its tests (valid and invalid cases) and its doc, and add it to the rules table in `packages/eslint-plugin/README.md`.
- Each new rule needs a violation fixture in `examples/typescript/ordering-service-violations/src/` (the examples test checks every rule is covered), and the clean example must keep passing.
- Rules use `createRule` from `src/utils/create-rule.ts` and classify files with `getContextLayerInfo(context)` from `src/utils/layers.ts`. Never parse paths in a rule directly.
- Every layout default (folders, kinds, sub-folders) must stay overridable through `settings.ddd`.
- Re-run `npm run bench` after adding or changing a rule and compare with `packages/eslint-plugin/bench/BASELINE.md`.
- Add a changeset (`npm run changeset`) for any user-facing package change.
- Do not lower coverage thresholds, the package size budget or the benchmark budget to get a change through; raise them only with a stated reason.
- TypeScript is pinned to 6.0.x because typescript-eslint does not support TypeScript 7 yet.
- Keep the author fields, LICENSE and NOTICE in sync. Author: David (https://github.com/davidpeled).
- Keep secrets out of this repo.

## CI

- `ci.yml`: `npm run check` on Node 22 and 24, rule benchmark, changeset present. The `PR checks` job aggregates them for branch protection (`.github/rulesets/main.json`).
- `security.yml`: npm audit, signatures, license check, dependency review, CodeQL, OSV (same scans as the author's other repos). See SECURITY.md.
- `release.yml`: Changesets version PR, then npm publish of `eslint-plugin-domain-driven-design` with provenance (trusted publishing, `npm` environment). See CONTRIBUTING.md.
