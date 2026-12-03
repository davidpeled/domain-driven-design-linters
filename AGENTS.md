# DDD Linters

Monorepo of linting packages that enforce Domain-Driven Design architecture.

- `packages/eslint-plugin`: ESLint flat-config plugin (TypeScript, ESM, npm workspace).
  Design and decisions: `docs/architecture/eslint-plugin.md`.
- `packages/python-plugin`: `flake8-domain-driven-design`, flake8 plugin and `ddd-lint` CLI (Python 3.11+,
  uv, not an npm workspace). Design: `docs/architecture/python-plugin.md` (only what differs from the ESLint one).
- `packages/csharp-analyzers`: `DomainDrivenDesign.Analyzers`, Roslyn analyzers on NuGet (.NET 10 SDK, not an npm
  workspace). Design: `docs/architecture/csharp-analyzers.md`.

The repo is an Nx workspace: every package has a `project.json` with the same target names (`format-check`,
`lint`, `typecheck`, `build`, `test`, `package`, `bench`), and the root `project.json` (project `workspace`)
holds the repo-wide checks. `npm run affected` runs every check a change reaches; `npx nx run <project>:<target>`
runs one. See CONTRIBUTING.md#nx.

Read the design doc before changing a rule's behavior. All three plugins implement the same rules; a change to
one rule's behavior belongs in all of them, or the difference is recorded in `docs/architecture/python-plugin.md`
or `docs/architecture/csharp-analyzers.md`.

## Layout

| Path                                                                   | What                                                                                    |
| ---------------------------------------------------------------------- | --------------------------------------------------------------------------------------- |
| `packages/eslint-plugin/src/rules/`                                    | One file per rule, registered in `src/rules/index.ts`                                   |
| `packages/eslint-plugin/src/utils/layers.ts`                           | Default layer layout, `settings.ddd` resolution, file classification                    |
| `packages/eslint-plugin/tests/rules/`                                  | One RuleTester suite per rule                                                           |
| `docs/eslint-plugin/rules/`                                            | One doc page per rule                                                                   |
| `packages/eslint-plugin/bench/`                                        | Rule benchmark and its baseline                                                         |
| `docs/architecture/`                                                   | Design docs                                                                             |
| `examples/typescript/ordering-service/`                                | Example DDD service that must pass every rule (test fixture and reference layout)       |
| `examples/typescript/ordering-service-violations/`                     | One file per rule that breaks it, headed `// expect: ddd/<rule>`                        |
| `scripts/`                                                             | Repo-level gates: licenses, package size, changelogs, CI affected-job selection         |
| `nx.json`, `project.json`, `packages/*/project.json`                   | Nx workspace: targets, their inputs (what `nx affected` diffs) and caching              |
| `packages/python-plugin/src/flake8_ddd/rules/`                         | One module per rule (`DDD00N`), registered in `rules/__init__.py`                       |
| `packages/python-plugin/src/flake8_ddd/layers.py`                      | File classification; `settings.py` holds the defaults and `[tool.ddd]` loading          |
| `packages/python-plugin/tests/`                                        | pytest: one suite per rule in `rules/`, plus settings, CLI, plugin, examples            |
| `docs/python-plugin/`                                                  | `getting-started.md` and one doc page per rule                                          |
| `examples/python/`                                                     | Same ordering service and violations for Python (`# expect: DDD00N`)                    |
| `packages/csharp-analyzers/src/DomainDrivenDesign.Analyzers/Rules/`    | One class per rule (`DDD00N`), listed in `RuleRegistry.cs`                              |
| `packages/csharp-analyzers/src/DomainDrivenDesign.Analyzers/Layers.cs` | File and namespace classification; `Settings.cs` holds the defaults and `ddd.*` loading |
| `packages/csharp-analyzers/tests/`                                     | xunit: one suite per rule in `Rules/`, plus settings, layers, package, examples         |
| `docs/csharp-analyzers/`                                               | `getting-started.md` and one doc page per rule                                          |
| `examples/csharp/`                                                     | Same ordering service and violations for C# (`// expect: DDD00N`)                       |
| `.claude-plugin/marketplace.json`, `plugins/`                          | Claude Code and Copilot plugin marketplace: one setup skill per linter                  |

## Rules when editing this repo

- `npm run check` must pass before you finish: build, package size, changelogs, format, lint (zero warnings), typecheck, tests with coverage thresholds.
- Add rules with `npm run new-rule <kebab-name>`, then fill in the rule, its tests (valid and invalid cases) and its doc, and add it to the rules table in `packages/eslint-plugin/README.md`.
- Each new rule needs a violation fixture in `examples/typescript/ordering-service-violations/src/` (the examples test checks every rule is covered), and the clean example must keep passing.
- Rules use `createRule` from `src/utils/create-rule.ts` and classify files with `getContextLayerInfo(context)` from `src/utils/layers.ts`. Never parse paths in a rule directly.
- Every layout default (folders, kinds, sub-folders) must stay overridable through `settings.ddd`.
- Re-run `npm run bench` after adding or changing a rule and compare with `packages/eslint-plugin/bench/BASELINE.md`.
- Add a changeset (`npm run changeset`) for any user-facing package change; CI fails a PR that changes a package's
  `published` files (project.json) without one, or without a CHANGELOG.md bullet for Python and C#. All packages are pre-1.0; the
  version policy is in CONTRIBUTING.md#versioning.
- Do not lower coverage thresholds, the package size budget or the benchmark budget to get a change through; raise them only with a stated reason.
- TypeScript is pinned to 6.0.x because typescript-eslint does not support TypeScript 7 yet.
- Keep the author fields, LICENSE and NOTICE in sync. Author: David (https://github.com/davidpeled).
- Keep secrets out of this repo.
- A target that reads files outside its package (examples, docs) lists them in its `inputs` in `project.json`,
  or `nx affected` skips it when only those files change.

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
- Releases are tag-driven (`python-v<version>`), not Changesets. A user-facing change gets a bullet under
  `## Unreleased` in `packages/python-plugin/CHANGELOG.md` (format: CONTRIBUTING.md#changelogs). A PR that
  only touches Python still needs an empty changeset for the CI check.

## Rules when editing the C# analyzers

- In `packages/csharp-analyzers`, these must pass: `dotnet restore DomainDrivenDesign.Analyzers.sln --locked-mode`,
  `dotnet format DomainDrivenDesign.Analyzers.sln --verify-no-changes`, `dotnet build -c Release` (warnings are
  errors), `dotnet test -c Release -p:CollectCoverage=true` (95% line and branch coverage).
- A new rule keeps the code it has in Python, gets a class in `Rules/` listed in `RuleRegistry`, a
  `Rules/<Name>Tests.cs`, `docs/csharp-analyzers/rules/<name>.md` headed `# DDD00N <name>`, a README row and a
  violation file in `examples/csharp/ordering-service-violations/`. `PackageTests` checks all of them.
- Rules read `context.Info` (from `Layers.ClassifyFile`) and `context.Dependencies`. Never parse paths in a rule.
- Every default stays overridable through `ddd.*` keys in `.globalconfig`.
- The analyzer targets netstandard2.0 and builds against Microsoft.CodeAnalysis.CSharp 4.8 (the .NET 8 SDK) so it
  loads in every supported host. Do not raise it without a stated reason.
- The package has no dependencies; keep it that way.
- Re-run the benchmark (`dotnet run -c Release --project bench/DomainDrivenDesign.Analyzers.Bench -- --files 1000`)
  after changing a rule and compare with `bench/BASELINE.md`.
- Releases are tag-driven (`csharp-v<version>`), not Changesets. A user-facing change gets a
  bullet under `## Unreleased` in `packages/csharp-analyzers/CHANGELOG.md`. A PR that only touches C# still needs
  an empty changeset.

## CI

- `ci.yml`: the `Workspace` job (format, changelogs, changeset present, a changelog entry for every package whose
  `published` files change unless the PR has the `no-changelog` label) runs `scripts/ci-affected.mjs`, which
  asks `nx affected` which package jobs the change reaches; those jobs run only their affected Nx tasks through
  `.github/actions/nx`: the ESLint plugin on Node 22 and 24, the Python plugin on 3.11 and 3.14, the C#
  analyzers on .NET 10, and each package's rule benchmark. A change to `nx.json` or `ci.yml` runs everything.
  The `PR checks` job aggregates them for branch protection (`.github/rulesets/main.json`); a skipped job passes.
- `security.yml`: npm audit, signatures, license check, pip-audit, NuGet audit, dependency review, CodeQL, OSV (same scans as the author's other repos). See SECURITY.md.
- `release.yml`: Changesets version PR, then npm publish of `eslint-plugin-domain-driven-design` with provenance (trusted publishing, `npm` environment). See CONTRIBUTING.md.
- `release-python.yml`: on a `python-v*` tag, runs the Nx checks, builds and publishes `flake8-domain-driven-design` to PyPI (trusted publishing, `pypi` environment).
- `tag-csharp.yml`: on a push to main that bumps the C# `<Version>`, creates the `csharp-v<version>` tag and dispatches `release-csharp.yml` on it.
- `release-csharp.yml`: on a `csharp-v*` tag (pushed or dispatched), runs the Nx checks, packs and publishes `DomainDrivenDesign.Analyzers` to nuget.org (trusted publishing, `nuget` environment, `NUGET_USER` secret).

## Rules when editing the AI assistant plugins

- `.claude-plugin/marketplace.json` lists every folder in `plugins/`; each plugin's `.claude-plugin/plugin.json`
  repeats its entry's `name`, `version` and `description`. `npm run check:marketplace` checks this, and
  `claude plugin validate .` checks the schema.
- A skill tells users how to install and configure a package, so when a package's install steps, settings or
  rule codes change, update its `plugins/ddd-*/skills/*/SKILL.md` in the same PR, and bump the plugin's
  version in both files.
