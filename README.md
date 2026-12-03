# DDD Linters

[![CI](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/ci.yml)
[![Security](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/security.yml/badge.svg?branch=main)](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/security.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A monorepo of linting packages that enforce **Domain-Driven Design** architecture rules
(layer boundaries, bounded-context isolation, aggregate rules, and so on).

| Package                                                        | Language   | Version                                                                                                                                     | Changelog                                           | Description                                  |
| -------------------------------------------------------------- | ---------- | ------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------- | -------------------------------------------- |
| [`eslint-plugin-domain-driven-design`](packages/eslint-plugin) | TypeScript | [![npm](https://img.shields.io/npm/v/eslint-plugin-domain-driven-design)](https://www.npmjs.com/package/eslint-plugin-domain-driven-design) | [CHANGELOG](packages/eslint-plugin/CHANGELOG.md)    | ESLint plugin with DDD rules                 |
| [`flake8-domain-driven-design`](packages/python-plugin)        | Python     | [![PyPI](https://img.shields.io/pypi/v/flake8-domain-driven-design)](https://pypi.org/project/flake8-domain-driven-design/)                 | [CHANGELOG](packages/python-plugin/CHANGELOG.md)    | flake8 plugin and `ddd-lint` CLI, same rules |
| [`DomainDrivenDesign.Analyzers`](packages/csharp-analyzers)    | C#         | [![NuGet](https://img.shields.io/nuget/v/DomainDrivenDesign.Analyzers)](https://www.nuget.org/packages/DomainDrivenDesign.Analyzers)        | [CHANGELOG](packages/csharp-analyzers/CHANGELOG.md) | Roslyn analyzers (NuGet), same rules         |

All three packages are **pre-1.0** (0.x). Until 1.0, a minor version may change what a rule reports or rename
a setting, and the changelog says so; a patch version only fixes bugs. Rule names and codes (`DDD001` to
`DDD008`) do not change. See [CONTRIBUTING.md](CONTRIBUTING.md#versioning).

Adding the Python linter to your own project: [docs/python-plugin/getting-started.md](docs/python-plugin/getting-started.md).
Adding the C# analyzers: [docs/csharp-analyzers/getting-started.md](docs/csharp-analyzers/getting-started.md).

## AI assistant plugins

This repository is also a plugin marketplace for [Claude Code](https://code.claude.com/docs/en/discover-plugins)
and [GitHub Copilot](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/plugins-finding-installing).
Each plugin has a skill that installs one linter in your project, maps your folder layout to its settings and
sets the severity you choose. It recommends **error**, so a layer violation fails the lint run or the build;
pick warn instead to adopt the rules step by step.

| Plugin       | Skill              | Sets up                                                                          |
| ------------ | ------------------ | -------------------------------------------------------------------------------- |
| `ddd-eslint` | `setup-ddd-eslint` | `eslint-plugin-domain-driven-design` in a flat ESLint config (`error` or `warn`) |
| `ddd-python` | `setup-ddd-python` | `flake8-domain-driven-design` with flake8 or `ddd-lint` (`error` or `warn`)      |
| `ddd-csharp` | `setup-ddd-csharp` | `DomainDrivenDesign.Analyzers` and `dotnet_diagnostic.DDD00N.severity` lines     |

**Claude Code.** Add the marketplace once, then install the plugins you need:

```sh
/plugin marketplace add davidpeled/domain-driven-design-linters
/plugin install ddd-eslint@domain-driven-design-linters
/plugin install ddd-python@domain-driven-design-linters
/plugin install ddd-csharp@domain-driven-design-linters
```

The same works from a shell with `claude plugin marketplace add ...` and `claude plugin install ...`. Then ask
"set up the DDD linter in this project", or run the skill directly: `/ddd-eslint:setup-ddd-eslint error`.

To offer the marketplace to everyone working in a repository, add it to that repository's
`.claude/settings.json`:

```json
{
  "extraKnownMarketplaces": {
    "domain-driven-design-linters": {
      "source": { "source": "github", "repo": "davidpeled/domain-driven-design-linters" }
    }
  },
  "enabledPlugins": { "ddd-eslint@domain-driven-design-linters": true }
}
```

**GitHub Copilot CLI.** Copilot reads the same marketplace file:

```sh
copilot plugin marketplace add davidpeled/domain-driven-design-linters
copilot plugin install ddd-eslint@domain-driven-design-linters
```

Inside a session, `/plugin marketplace add davidpeled/domain-driven-design-linters` and
`/plugin install ddd-eslint@domain-driven-design-linters` do the same. Swap in `ddd-python` or `ddd-csharp` for
the other linters.

**GitHub Copilot in VS Code.** Run **Chat: Manage Plugin Marketplaces** from the Command Palette, choose
**Add Marketplace...** and enter `davidpeled/domain-driven-design-linters`. Then open the chat customizations,
search for `ddd` and install the plugin you need. **Chat: Install Plugin from Source** with
`davidpeled/domain-driven-design-linters` also works without adding the marketplace.

The marketplace is `.claude-plugin/marketplace.json` and the plugins are in [`plugins/`](plugins);
`npm run check:marketplace` checks that they agree.

## Requirements

- Node.js 22.18+ (the current LTS is recommended; `.nvmrc` points nvm/fnm at it)
- npm 10+ (ships with Node)
- For the Python plugin: Python 3.11+ and [uv](https://docs.astral.sh/uv/) (see [CONTRIBUTING.md](CONTRIBUTING.md#setup))
- For the C# analyzers: the [.NET 10 SDK](https://dotnet.microsoft.com/download) (see [CONTRIBUTING.md](CONTRIBUTING.md#setup))

## Getting started

```sh
npm install
npm run check   # build, package size, format, lint, typecheck, tests + coverage
```

The repo is an [Nx](https://nx.dev) workspace: each package is an Nx project (`project.json`) with the same
targets (`format-check`, `lint`, `typecheck`, `build`, `test`, `package`, `bench`), whatever its language.
`npx nx affected -t test` runs only the tests a change reaches, `npx nx run python-plugin:test` runs one
package's, and results are cached locally. See [CONTRIBUTING.md](CONTRIBUTING.md#nx).

## Scripts

| Command                     | What it does                                             |
| --------------------------- | -------------------------------------------------------- |
| `npm run build`             | Build the ESLint plugin to `dist/`                       |
| `npm run test`              | Run the ESLint plugin's tests with coverage (Vitest)     |
| `npm run typecheck`         | Type-check the ESLint plugin and the TS example service  |
| `npm run lint` / `lint:fix` | Lint the repo's TypeScript and scripts                   |
| `npm run affected`          | Run the checks of every package a change reaches (Nx)    |
| `npm run check:all`         | Run every package's checks (needs uv and the .NET SDK)   |
| `npm run graph`             | Show the Nx project graph                                |
| `npm run format`            | Format with Prettier                                     |
| `npm run new-rule <name>`   | Scaffold a new ESLint rule (source, test, doc, registry) |
| `npm run audit`             | Check dependencies for known vulnerabilities (CVEs)      |
| `npm run check:licenses`    | Check dependency licenses against the allow-lists        |
| `npm run check:size`        | Check the npm package size budget (after a build)        |
| `npm run check:changelogs`  | Check every package's CHANGELOG.md against its version   |
| `npm run check:marketplace` | Check the AI assistant plugin marketplace and its skills |
| `npm run changeset`         | Record a release note for a package change               |
| `npm run release`           | Build and publish changed packages to npm                |

## Layout

```
docs/
  architecture/      Design docs (eslint-plugin.md, python-plugin.md, csharp-analyzers.md)
  eslint-plugin/     ESLint plugin docs (rules/: one page per rule)
  python-plugin/     Python plugin docs (getting-started.md, rules/: one page per rule)
  csharp-analyzers/  C# analyzers docs (getting-started.md, rules/: one page per rule)
examples/
  typescript/        Example DDD service that passes every rule, plus one broken file per rule (test fixtures)
  python/            The same for the Python plugin
  csharp/            The same for the C# analyzers
plugins/             Claude Code and GitHub Copilot plugins (one setup skill per linter), listed in .claude-plugin/
packages/
  eslint-plugin/     ESLint plugin (npm workspace)
  python-plugin/     flake8 plugin and ddd-lint CLI (Python, uv; not an npm workspace)
  csharp-analyzers/  Roslyn analyzers NuGet package (.NET; not an npm workspace)
.changeset/          Versioning and changelogs (Changesets)
.github/workflows/   CI (check, benchmark, Python checks, C# checks), Security (npm audit, pip-audit, NuGet audit, dependency review, CodeQL, licenses, OSV), Release (Changesets + npm publish), Release (Python plugin, PyPI) and Release (C# analyzers, nuget.org)
```

New packages go in `packages/<name>` and are picked up automatically by the `workspaces` field in the root `package.json`.
Add a reference to the root `tsconfig.json` for each new TypeScript package.

## Releasing

Each package is versioned and released on its own, with the same version scheme and changelog layout
([CONTRIBUTING.md](CONTRIBUTING.md#versioning)):

| Package                              | Version in                                           | Changelog entry                       | Released by                                    |
| ------------------------------------ | ---------------------------------------------------- | ------------------------------------- | ---------------------------------------------- |
| `eslint-plugin-domain-driven-design` | `packages/eslint-plugin/package.json`                | a changeset (`npm run changeset`)     | merging the "chore: version packages" PR (npm) |
| `flake8-domain-driven-design`        | `packages/python-plugin/pyproject.toml`              | `## Unreleased` in its `CHANGELOG.md` | a `python-v<version>` tag (PyPI)               |
| `DomainDrivenDesign.Analyzers`       | `<Version>` in `DomainDrivenDesign.Analyzers.csproj` | `## Unreleased` in its `CHANGELOG.md` | a `csharp-v<version>` tag (nuget.org)          |

See [CONTRIBUTING.md](CONTRIBUTING.md#release-process) for the steps.

## Architecture

The design, the layer model and the decisions behind each rule are in
[docs/architecture/eslint-plugin.md](docs/architecture/eslint-plugin.md). What changes for Python is in
[docs/architecture/python-plugin.md](docs/architecture/python-plugin.md), and for C# in
[docs/architecture/csharp-analyzers.md](docs/architecture/csharp-analyzers.md).

## Next goals

What is planned, roughly in order. Pick an unchecked item, open an issue to say you are on it, and
tick it in the PR that finishes it.

### TODO: publish the Python plugin to PyPI

`flake8-domain-driven-design` 0.1.0 is built and tested but **not published yet**.

- [ ] On pypi.org, add a pending trusted publisher for `flake8-domain-driven-design`: owner
      `davidpeled`, repository `domain-driven-design-linters`, workflow `release-python.yml`,
      environment `pypi` ([details](CONTRIBUTING.md#python-plugin-release)).
- [ ] In the repository settings, create the `pypi` environment (optionally with required reviewers).
- [ ] Merge the PR that adds the Python plugin and check that its new CI jobs pass on GitHub
      (`Python plugin (3.11 / 3.14)`, `Python rule benchmark`, `pip-audit`, `CodeQL (python)`).
- [ ] Apply the updated ruleset so those checks are required:
      `gh api -X PUT repos/davidpeled/domain-driven-design-linters/rulesets/<id> --input .github/rulesets/main.json`
      (list the ids with `gh api repos/davidpeled/domain-driven-design-linters/rulesets`).
- [ ] Tag the merge commit and push it: `git tag python-v0.1.0 && git push origin python-v0.1.0`.
- [ ] Check that `pip install "flake8-domain-driven-design[flake8]"` works in a clean environment and
      that `ddd-lint --list-rules` prints the eight rules.

### TODO: publish the C# analyzers to nuget.org

`DomainDrivenDesign.Analyzers` 0.1.0 is published on nuget.org (2026-12-02); one check left.

- [x] Merge the PR that adds the C# analyzers and check that its new CI jobs pass on GitHub
      (`C# analyzers`, `C# rule benchmark`, `NuGet audit (C# analyzers)`, `CodeQL (csharp)`).
- [x] Apply the updated ruleset so those checks are required:
      `gh api -X PUT repos/davidpeled/domain-driven-design-linters/rulesets/<id> --input .github/rulesets/main.json`.
- [x] Pin `actions/setup-dotnet` to a commit SHA in `ci.yml` and `security.yml`, like the other actions.
- [x] Add `release-csharp.yml`, mirroring `release-python.yml`: on a `csharp-v*` tag, check that the tag matches
      `<Version>` in the analyzer's `.csproj`, run the checks, `dotnet pack`, and push to nuget.org with trusted
      publishing (`NuGet/login` pinned to a commit SHA, `nuget` environment, `id-token: write`).
- [x] On nuget.org, add a trusted publishing policy (account menu, Trusted Publishing): owner `davidpeled`,
      repository `domain-driven-design-linters`, workflow `release-csharp.yml`, environment `nuget`, package
      `DomainDrivenDesign.Analyzers`. Reserve the
      `DomainDrivenDesign.` ID prefix if you want it.
- [x] In the repository settings, create the `nuget` environment (optionally with required reviewers) with a
      `NUGET_USER` secret holding your nuget.org profile name (not your email).
- [x] Tag the merge commit and push it: `git tag csharp-v0.1.0 && git push origin csharp-v0.1.0`.
- [ ] Check that `dotnet add package DomainDrivenDesign.Analyzers` works in a new project and that a file in
      the wrong layer gets `DDD001` on `dotnet build`.

### Python plugin

- [ ] Settle the open questions in
      [docs/architecture/python-plugin.md](docs/architecture/python-plugin.md#open-questions):
      `I`-prefixed port names, allowing `typing_extensions` in the domain by default, SARIF output.
- [ ] Ship a pre-commit hook (`.pre-commit-hooks.yaml`) so projects can use the plugin without a local hook.
- [ ] Benchmark it on real Python DDD services, as the ESLint baseline does, not only generated files.

### More languages

- [x] C# / .NET: Roslyn analyzers (NuGet) with the same rules and codes, a C# ordering service and
      violation examples ([design](docs/architecture/csharp-analyzers.md)).
- [ ] C#: settle the open questions in
      [docs/architecture/csharp-analyzers.md](docs/architecture/csharp-analyzers.md#open-questions) and add
      code fixes (move file, add `using`) where a fix is unambiguous.
- [ ] Move the language-neutral part of each rule (what and why) to `docs/rules/`, so every plugin's doc
      page only covers its own syntax and options.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for setup, adding rules, CI and the release process.
Everyone taking part is expected to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Author

Created and maintained by David ([@davidpeled](https://github.com/davidpeled)). See [AUTHORS.md](AUTHORS.md)
for contributors and [NOTICE](NOTICE) for third-party acknowledgements.

## License

[MIT](LICENSE) © 2026 David
