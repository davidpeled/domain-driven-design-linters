# Contributing

Thanks for helping. By taking part you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Setup

Node.js 22.18+ and npm 10+.

```sh
npm install
npm run check   # build, package size, format, lint (zero warnings), typecheck, tests + coverage
```

The Python plugin (`packages/python-plugin`) is not an npm workspace. It needs
[uv](https://docs.astral.sh/uv/) and Python 3.11+:

```sh
cd packages/python-plugin
uv sync
uv run ruff format --check . && uv run ruff check . && uv run mypy
uv run coverage run -m pytest && uv run coverage report   # fails under 95% branch coverage
uv run python bench/run.py --files 1000 --budget 5
```

The C# analyzers (`packages/csharp-analyzers`) are not an npm workspace either. They need the
[.NET 10 SDK](https://dotnet.microsoft.com/download) (`global.json`):

```sh
cd packages/csharp-analyzers
dotnet restore DomainDrivenDesign.Analyzers.sln --locked-mode
dotnet format DomainDrivenDesign.Analyzers.sln --verify-no-changes
dotnet build DomainDrivenDesign.Analyzers.sln -c Release          # warnings are errors; builds the example service
dotnet test DomainDrivenDesign.Analyzers.sln -c Release -p:CollectCoverage=true   # fails under 95% line or branch
dotnet run -c Release --project bench/DomainDrivenDesign.Analyzers.Bench -- --files 1000 --budget 5
```

After changing a package version in `Directory.Packages.props`, run `dotnet restore --force-evaluate` to update
the `packages.lock.json` files.

## Nx

The repo is an [Nx](https://nx.dev) workspace. Each package is an Nx project with a `project.json`, and the root
`project.json` (project `workspace`) holds the repo-wide checks. The targets have the same names in every
language:

| Target         | `workspace`            | `eslint-plugin`           | `python-plugin`        | `csharp-analyzers`             |
| -------------- | ---------------------- | ------------------------- | ---------------------- | ------------------------------ |
| `format-check` | Prettier, whole repo   |                           | `ruff format --check`  | `dotnet format`                |
| `lint`         | ESLint on `scripts/`   | ESLint (zero warnings)    | `ruff check`           |                                |
| `typecheck`    |                        | `tsc`, plugin and example | `mypy`, plugin/example |                                |
| `build`        |                        | `tsc` to `dist/`          |                        | `dotnet build` (incl. example) |
| `test`         |                        | Vitest + coverage         | pytest + coverage      | xunit + coverage               |
| `package`      |                        | npm pack size budget      | `uv build`, size       | `dotnet pack`, size            |
| `bench`        |                        | rule benchmark            | rule benchmark         | rule benchmark                 |
| `changelogs`   | `check-changelogs.mjs` |                           |                        |                                |

```sh
npx nx run python-plugin:test                    # one target of one package
npx nx run-many -t lint test -p csharp-analyzers # several targets
npm run affected                                 # every check a change (vs main) reaches
npx nx affected -t test --base=HEAD~1            # against another base
npx nx run python-plugin:bench --files 1000 --budget 5   # extra arguments go to the command
npx nx graph                                     # the project graph in a browser
```

`nx affected` works per task: each target lists its `inputs` in `project.json` (its own sources, plus the
example service and doc pages it reads: the Python and C# tests compare their rules with the ESLint plugin's
docs, so a new ESLint rule doc runs their tests too). A change to `nx.json` or `.github/workflows/ci.yml` runs
everything. Results are cached in `.nx/` (not committed); the .NET build, test and pack targets are not
cached, MSBuild has its own incremental build. A new target that reads files outside its package must list them
in its `inputs`, or `nx affected` will skip it when only those files change.

## Adding a rule

```sh
npm run new-rule <kebab-case-name>
```

This creates the rule, its test and its doc page, and registers the rule. Fill in all three, add
the rule to the table in `packages/eslint-plugin/README.md`, and make sure `npm run check` passes.

Every rule also needs a file in `examples/typescript/ordering-service-violations/src/` that breaks it, starting with
`// expect: ddd/<rule-name>`; the examples test fails until it exists. If the rule could flag the clean
`examples/typescript/ordering-service`, adjust the example so it still passes every rule.

A rule belongs in both plugins. For Python, add a module in `packages/python-plugin/src/flake8_ddd/rules/`
with the next free `DDD` code, register it in `rules/__init__.py`, and add
`tests/rules/test_<name>.py`, `docs/python-plugin/rules/<name>.md` (headed `# DDD00N <name>`), a row
in `packages/python-plugin/README.md` and a file in `examples/python/ordering-service-violations/src/`
headed `# expect: DDD00N`. `tests/test_plugin.py` and `tests/test_examples.py` fail until all of them
exist. Codes are never reused.

For C#, add a class in `packages/csharp-analyzers/src/DomainDrivenDesign.Analyzers/Rules/` with the same
code, list it in `RuleRegistry`, and add `tests/.../Rules/<Name>Tests.cs`,
`docs/csharp-analyzers/rules/<name>.md` (headed `# DDD00N <name>`), a row in
`packages/csharp-analyzers/README.md` and a file in `examples/csharp/ordering-service-violations/` headed
`// expect: DDD00N`. `PackageTests` and `ExamplesTests` fail until all of them exist.

## Pull requests

1. Branch from `main`.
2. Add a changeset describing the user-facing change: `npm run changeset`
   (pick the package and `patch`, `minor` or `major`). For changes that need no release,
   use `npx changeset add --empty`.
3. Open a PR. CI (`.github/workflows/ci.yml`) must pass. Its `Workspace` job checks formatting, the changelogs
   and that a changeset is present, then asks `nx affected` which packages the change reaches; only their jobs
   run, and only the affected tasks within them ([Nx](#nx)). The ESLint plugin's checks run on Node 22 and 24,
   the Python plugin's on Python 3.11 and 3.14 and the C# analyzers' on .NET 10, and each package's rule
   benchmark fails above 5 ms of rule time per 1,000 lines. Run `npm run bench` locally when you add or change
   a rule. The Security workflow (`.github/workflows/security.yml`, see [SECURITY.md](SECURITY.md)) runs on
   every PR too.
4. Review: [@davidpeled](https://github.com/davidpeled) is the code owner for the whole repo
   (`.github/CODEOWNERS`) and is requested for review automatically. The `main` ruleset requires
   that approval (1 approval, from a code owner, after the last push) and every required check.

## Versioning

Every package follows [Semantic Versioning](https://semver.org/) and is versioned on its own: a change to one
plugin does not bump the others. All three started at **0.1.0** and stay **pre-1.0** while the rules and settings
settle:

| Change                                                                       | Before 1.0 | From 1.0 |
| ---------------------------------------------------------------------------- | ---------- | -------- |
| A rule reports more or different code, a setting is renamed or removed       | minor      | major    |
| A new rule, a new setting, a new default kind or sub-folder (opt-in or safe) | minor      | minor    |
| A bug fix, a false positive removed, a doc fix                               | patch      | patch    |

A breaking change before 1.0 starts its changelog line with **Breaking:** and says how to migrate. Rule names
and codes (`DDD001` to `DDD008`) are stable: a removed rule's code is never reused. A rule's behavior change
belongs in all three plugins (see `AGENTS.md`), so it usually means a release of each, with matching changelog
lines.

### Changelogs

Each package has a `CHANGELOG.md` in the same shape: `# <package name>`, then one `## x.y.z` per release,
newest first, each with `### Major Changes`, `### Minor Changes` or `### Patch Changes` and one bullet per
change. `npm run check:changelogs` (part of `npm run check`) fails when a changelog is out of shape or its
newest version is not the package's version.

- **npm** (`packages/eslint-plugin`): do not edit the changelog. Add a changeset (`npm run changeset`); the
  version PR writes the entry.
- **Python and C#** (`packages/python-plugin`, `packages/csharp-analyzers`): add your bullet under
  `## Unreleased`, in the section for its bump, in the same PR as the change. A release renames
  `## Unreleased` to the new version and adds an empty `## Unreleased` above it. These PRs still need an
  empty changeset (`npx changeset add --empty`) for the CI check.

A PR that changes what a package publishes needs that entry; CI's `Check changelog entries` step
(`scripts/check-changelog-entries.mjs`) fails without it. What a package publishes is the `published` input in its
`project.json`: its sources, manifest (`package.json`, `pyproject.toml`, `Directory.Build.props`), README, LICENSE
and NOTICE. Tests, docs, examples, benchmarks and lock files never need one. For a change that ships but changes
nothing for users (a README typo, a refactor), add the `no-changelog` label to the PR instead. The release bot's
version PR and Dependabot's PRs are exempt.

## Release process

Releases are automated with [Changesets](https://github.com/changesets/changesets) and the
`Release` workflow (`.github/workflows/release.yml`):

1. PRs with changesets merge to `main`.
2. The workflow opens (or updates) a **"chore: version packages"** PR that bumps versions and
   writes `CHANGELOG.md` entries.
3. Merging that PR runs the workflow again, which publishes the new versions to npm with
   provenance and pushes git tags.

### One-time setup (maintainers)

1. **Create the repo** at `github.com/davidpeled/domain-driven-design-linters` and push `main`
   (npm provenance checks that `repository.url` in `packages/eslint-plugin/package.json` matches).
2. **Workflow permissions**: Settings > Actions > General > Workflow permissions >
   "Read and write permissions" and "Allow GitHub Actions to create and approve pull requests".
3. **Protect `main`** (Settings > Rules > Rulesets, target `main`):
   - Require a pull request before merging with 1 approval, "Require review from Code Owners" and
     approval of the most recent push; dismiss stale approvals, require conversation resolution.
   - Bypass list: the Admin role, "For pull requests only". GitHub does not let authors approve
     their own PRs, so this lets the single maintainer merge their own PRs; direct pushes to `main`
     stay blocked for everyone.
   - Require status checks to pass, with branches up to date: `PR checks` (CI; it fails when
     any CI job fails), `npm audit`, `pip-audit (Python plugin)`, `NuGet audit (C# analyzers)`,
     `Dependency review`, `CodeQL (javascript-typescript)`, `CodeQL (python)`, `CodeQL (csharp)`,
     `CodeQL (actions)`.
   - Block force pushes and deletions. Optionally require linear history.

   Or apply it with the GitHub CLI: `gh api -X POST repos/davidpeled/domain-driven-design-linters/rulesets --input .github/rulesets/main.json`.

4. **First npm publish** (the package does not exist on npm yet, and trusted publishing can only
   be configured for an existing package):
   - Create a granular npm access token with read and write access to packages and "bypass 2FA"
     enabled, and save it as the `NPM_TOKEN` secret of the `npm` environment
     (Settings > Environments > npm, created on the first Release run, or create it yourself).
   - Merge the "chore: version packages" PR. The Release workflow publishes
     `eslint-plugin-domain-driven-design` with provenance.
5. **Switch to trusted publishing** (no long-lived token): on npmjs.com, open the package >
   Settings > Trusted publishing > GitHub Actions, with owner `davidpeled`, repository
   `domain-driven-design-linters`, workflow `release.yml`, environment `npm`. Then delete the
   `NPM_TOKEN` secret and revoke the token. Optionally set "Require two-factor authentication and
   disallow tokens" in the package's publishing access.
6. **Optional, recommended**: add a `RELEASE_PR_TOKEN` secret (fine-grained PAT or GitHub App
   token with contents and pull-requests write on this repo). PRs opened with the default
   `GITHUB_TOKEN` do not trigger workflows, so without it the version PR has no CI runs and the
   required checks never report; you would have to push an empty commit to that branch yourself.

### Python plugin release

Changesets only handles npm packages. To release `flake8-domain-driven-design`:

1. In a PR, bump `version` in `packages/python-plugin/pyproject.toml` (`uv version --bump minor`
   inside that folder) and, in `packages/python-plugin/CHANGELOG.md`, rename `## Unreleased` to the new
   version and add an empty `## Unreleased` above it ([Changelogs](#changelogs)). The PR still needs an
   empty changeset (`npx changeset add --empty`).
2. After it merges, tag the merge commit and push the tag:
   `git tag python-v<version> && git push origin python-v<version>`.
3. `.github/workflows/release-python.yml` checks that the tag matches the version and that the changelog has
   an entry for it, runs the checks,
   builds, and publishes to PyPI with trusted publishing and attestations.

> **TODO:** the first PyPI release has not happened yet. The steps are tracked in the
> [README's next goals](README.md#todo-publish-the-python-plugin-to-pypi).

One-time setup: on pypi.org, add a pending trusted publisher for project
`flake8-domain-driven-design` with owner `davidpeled`, repository `domain-driven-design-linters`,
workflow `release-python.yml` and environment `pypi`, and create the `pypi` environment in the
repository settings (optionally with required reviewers). No API token is needed.

### C# analyzers release

Changesets does not handle NuGet either. To release `DomainDrivenDesign.Analyzers`:

1. In a PR, bump `<Version>` in
   `packages/csharp-analyzers/src/DomainDrivenDesign.Analyzers/DomainDrivenDesign.Analyzers.csproj` and, in
   `packages/csharp-analyzers/CHANGELOG.md`, rename `## Unreleased` to the new version and add an empty
   `## Unreleased` above it ([Changelogs](#changelogs)). The PR still needs an empty changeset
   (`npx changeset add --empty`).
2. When it merges, `.github/workflows/tag-csharp.yml` sees a version with no `csharp-v<version>` tag, tags the
   merge commit and starts the release. Merges that leave `<Version>` alone do nothing. (Pushing the tag by hand,
   `git tag csharp-v<version> && git push origin csharp-v<version>`, still works.)
3. `.github/workflows/release-csharp.yml` checks that the tag matches the version and that the changelog has an
   entry for it, runs the checks, packs, and pushes to nuget.org with trusted publishing.

One-time setup: on nuget.org, add a trusted publishing policy (account menu > Trusted Publishing) with owner
`davidpeled`, repository `domain-driven-design-linters`, workflow `release-csharp.yml`, environment `nuget` and package `DomainDrivenDesign.Analyzers`.
In the repository settings, create the `nuget` environment (optionally with required reviewers) with a
`NUGET_USER` secret holding your nuget.org profile name (not your email); the environment requires your approval and only accepts `csharp-v*` tags. No API key is stored: `NuGet/login`
exchanges the workflow's OIDC token for a short-lived one.

### Manual release (fallback)

```sh
npm run version-packages   # apply changesets, bump versions, write changelogs
git commit -am "chore: version packages"
npm login
npm run release            # build and publish, then `git push --follow-tags`
```
