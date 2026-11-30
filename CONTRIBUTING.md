# Contributing

Thanks for helping. By taking part you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Setup

Node.js 22.18+ and npm 10+.

```sh
npm install
npm run check   # build, package size, format, lint (zero warnings), typecheck, tests + coverage
```

## Adding a rule

```sh
npm run new-rule <kebab-case-name>
```

This creates the rule, its test and its doc page, and registers the rule. Fill in all three, add
the rule to the table in `packages/eslint-plugin/README.md`, and make sure `npm run check` passes.

Every rule also needs a file in `examples/typescript/ordering-service-violations/src/` that breaks it, starting with
`// expect: ddd/<rule-name>`; the examples test fails until it exists. If the rule could flag the clean
`examples/typescript/ordering-service`, adjust the example so it still passes every rule.

## Pull requests

1. Branch from `main`.
2. Add a changeset describing the user-facing change: `npm run changeset`
   (pick the package and `patch`, `minor` or `major`). For changes that need no release,
   use `npx changeset add --empty`.
3. Open a PR. CI (`.github/workflows/ci.yml`) must pass: it runs `npm run check` on Node 22 and
   24, checks that a changeset is present, and benchmarks the rules (`npm run bench`; it fails
   above 5 ms of rule time per 1,000 lines). Run `npm run bench` locally when you add or change a
   rule. The Security workflow (`.github/workflows/security.yml`, see [SECURITY.md](SECURITY.md))
   runs on every PR too.
4. Review: [@davidpeled](https://github.com/davidpeled) is the code owner for the whole repo
   (`.github/CODEOWNERS`) and is requested for review automatically. To make that review
   required, set approvals to 1 and enable "Require review from Code Owners" in the `main` ruleset.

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
   - Require a pull request before merging, dismiss stale approvals, require conversation
     resolution. Approvals are 0 while there is a single maintainer (GitHub does not let authors
     approve their own PRs); raise to 1 with "Require review from Code Owners" once there is a
     second maintainer.
   - Require status checks to pass, with branches up to date: `PR checks` (CI; it fails when
     any CI job fails), `npm audit`, `Dependency review`, `CodeQL (javascript-typescript)`,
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

### Manual release (fallback)

```sh
npm run version-packages   # apply changesets, bump versions, write changelogs
git commit -am "chore: version packages"
npm login
npm run release            # build and publish, then `git push --follow-tags`
```
