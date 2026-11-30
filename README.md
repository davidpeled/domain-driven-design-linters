# DDD Linters

A monorepo of linting packages that enforce **Domain-Driven Design** architecture rules
(layer boundaries, bounded-context isolation, aggregate rules, and so on).

| Package                                                        | Language   | Description                                  |
| -------------------------------------------------------------- | ---------- | -------------------------------------------- |
| [`eslint-plugin-domain-driven-design`](packages/eslint-plugin) | TypeScript | ESLint plugin with DDD rules                 |
| [`flake8-domain-driven-design`](packages/python-plugin)        | Python     | flake8 plugin and `ddd-lint` CLI, same rules |
| [`DomainDrivenDesign.Analyzers`](packages/csharp-analyzers)    | C#         | Roslyn analyzers (NuGet), same rules         |

Adding the Python linter to your own project: [docs/python-plugin/getting-started.md](docs/python-plugin/getting-started.md).
Adding the C# analyzers: [docs/csharp-analyzers/getting-started.md](docs/csharp-analyzers/getting-started.md).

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

## Scripts

| Command                     | What it does                                             |
| --------------------------- | -------------------------------------------------------- |
| `npm run build`             | Build every package to `dist/`                           |
| `npm run test`              | Run every package's tests (Vitest)                       |
| `npm run test:coverage`     | Run tests with coverage (fails below the thresholds)     |
| `npm run typecheck`         | Type-check every package                                 |
| `npm run lint` / `lint:fix` | Lint the whole repo                                      |
| `npm run format`            | Format with Prettier                                     |
| `npm run new-rule <name>`   | Scaffold a new ESLint rule (source, test, doc, registry) |
| `npm run audit`             | Check dependencies for known vulnerabilities (CVEs)      |
| `npm run check:licenses`    | Check dependency licenses against the allow-lists        |
| `npm run check:size`        | Check the npm package size budget (after a build)        |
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
packages/
  eslint-plugin/     ESLint plugin (npm workspace)
  python-plugin/     flake8 plugin and ddd-lint CLI (Python, uv; not an npm workspace)
  csharp-analyzers/  Roslyn analyzers NuGet package (.NET; not an npm workspace)
.changeset/          Versioning and changelogs (Changesets)
.github/workflows/   CI (check, benchmark, Python checks, C# checks), Security (npm audit, pip-audit, NuGet audit, dependency review, CodeQL, licenses, OSV), Release (Changesets + npm publish) and Release (Python plugin, PyPI)
```

New packages go in `packages/<name>` and are picked up automatically by the `workspaces` field in the root `package.json`.
Add a reference to the root `tsconfig.json` for each new TypeScript package.

## Releasing

Releases are automated with Changesets and GitHub Actions; see
[CONTRIBUTING.md](CONTRIBUTING.md#release-process).

1. Add a changeset in your PR: `npm run changeset`.
2. After merge, the Release workflow opens a "chore: version packages" PR.
3. Merging that PR publishes the new version to npm with provenance.

The Python plugin is released by pushing a `python-v<version>` tag; see
[CONTRIBUTING.md](CONTRIBUTING.md#python-plugin-release). The C# analyzers have no release workflow yet; see
[CONTRIBUTING.md](CONTRIBUTING.md#c-analyzers-release).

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

`DomainDrivenDesign.Analyzers` 0.1.0 is built, tested and packed in CI but **not published yet**, and the release
workflow comes in a later PR.

- [ ] Merge the PR that adds the C# analyzers and check that its new CI jobs pass on GitHub
      (`C# analyzers`, `C# rule benchmark`, `NuGet audit (C# analyzers)`, `CodeQL (csharp)`).
- [ ] Apply the updated ruleset so those checks are required:
      `gh api -X PUT repos/davidpeled/domain-driven-design-linters/rulesets/<id> --input .github/rulesets/main.json`.
- [ ] Pin `actions/setup-dotnet` to a commit SHA in `ci.yml` and `security.yml`, like the other actions (it
      uses the `v5` tag for now, marked `TODO`).
- [ ] Add `release-csharp.yml`, mirroring `release-python.yml`: on a `csharp-v*` tag, check that the tag matches
      `<Version>` in the analyzer's `.csproj`, run the checks, `dotnet pack`, and push to nuget.org with trusted
      publishing (`NuGet/login` pinned to a commit SHA, `nuget` environment, `id-token: write`).
- [ ] On nuget.org, add a trusted publishing policy (account menu, Trusted Publishing): owner `davidpeled`,
      repository `domain-driven-design-linters`, workflow `release-csharp.yml`, environment `nuget`. Reserve the
      `DomainDrivenDesign.` ID prefix if you want it.
- [ ] In the repository settings, create the `nuget` environment (optionally with required reviewers) with a
      `NUGET_USER` secret holding your nuget.org profile name (not your email).
- [ ] Tag the merge commit and push it: `git tag csharp-v0.1.0 && git push origin csharp-v0.1.0`.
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
