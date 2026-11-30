# DDD Linters

Monorepo of linting packages that enforce Domain-Driven Design architecture.

- `packages/eslint-plugin`: ESLint flat-config plugin (TypeScript, ESM, npm workspace).
  Design and decisions: `docs/architecture/eslint-plugin.md`.
- `packages/python-plugin`: `flake8-domain-driven-design`, flake8 plugin and `ddd-lint` CLI (Python 3.11+,
  uv, not an npm workspace). Design: `docs/architecture/python-plugin.md` (only what differs from the ESLint one).

Read the design doc before changing a rule's behavior. Both plugins implement the same rules; a change to
one rule's behavior belongs in both, or the difference is recorded in `docs/architecture/python-plugin.md`.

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
| `packages/python-plugin/src/flake8_ddd/rules/`     | One module per rule (`DDD00N`), registered in `rules/__init__.py`                 |
| `packages/python-plugin/src/flake8_ddd/layers.py`  | File classification; `settings.py` holds the defaults and `[tool.ddd]` loading    |
| `packages/python-plugin/tests/`                    | pytest: one suite per rule in `rules/`, plus settings, CLI, plugin, examples      |
| `docs/python-plugin/`                              | `getting-started.md` and one doc page per rule                                    |
| `examples/python/`                                 | Same ordering service and violations for Python (`# expect: DDD00N`)              |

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

## Rules when editing the Python plugin

- In `packages/python-plugin`, these must pass: `uv run ruff format --check .`, `uv run ruff check .`,
  `uv run mypy` (strict), `uv run coverage run -m pytest && uv run coverage report` (95% branch coverage).
- A new rule gets the next `DDD` code (never reuse one), a rules module, `tests/rules/test_<name>.py`,
  `docs/python-plugin/rules/<name>.md` headed `# DDD00N <name>`, a README row and a violation file in
  `examples/python/ordering-service-violations/src/`. `tests/test_plugin.py` checks all of them.
- Rules read `context.info` (from `layers.classify`) and `context.imports`. Never parse paths in a rule.
- Every default stays overridable through `[tool.ddd]`.
- Re-run `uv run python bench/run.py --files 1000` after changing a rule and compare with `bench/BASELINE.md`.
- The package has no runtime dependencies; keep it that way (flake8 is an optional extra).
- Releases are tag-driven (`python-v<version>`), not Changesets. A PR that only touches Python still
  needs an empty changeset for the CI check.

## CI

- `ci.yml`: `npm run check` on Node 22 and 24, rule benchmark, Python plugin checks on 3.11 and 3.14,
  Python benchmark, changeset present. The `PR checks` job aggregates them for branch protection (`.github/rulesets/main.json`).
- `security.yml`: npm audit, signatures, license check, pip-audit, dependency review, CodeQL, OSV (same scans as the author's other repos). See SECURITY.md.
- `release.yml`: Changesets version PR, then npm publish of `eslint-plugin-domain-driven-design` with provenance (trusted publishing, `npm` environment). See CONTRIBUTING.md.
- `release-python.yml`: on a `python-v*` tag, checks, builds and publishes `flake8-domain-driven-design` to PyPI (trusted publishing, `pypi` environment).
