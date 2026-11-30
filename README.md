# DDD Linters

A monorepo of linting packages that enforce **Domain-Driven Design** architecture rules
(layer boundaries, bounded-context isolation, aggregate rules, and so on).

| Package                                                        | Description                  |
| -------------------------------------------------------------- | ---------------------------- |
| [`eslint-plugin-domain-driven-design`](packages/eslint-plugin) | ESLint plugin with DDD rules |

## Requirements

- Node.js 22.18+ (the current LTS is recommended; `.nvmrc` points nvm/fnm at it)
- npm 10+ (ships with Node)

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
  architecture/      Design docs (start with eslint-plugin.md)
  eslint-plugin/     ESLint plugin docs (rules/: one page per rule)
examples/
  typescript/        Example DDD service that passes every rule, plus one broken file per rule (test fixtures)
packages/
  eslint-plugin/     ESLint plugin (first package)
.changeset/          Versioning and changelogs (Changesets)
.github/workflows/   CI (check, benchmark), Security (npm audit, dependency review, CodeQL, licenses, OSV) and Release (Changesets + npm publish)
```

New packages go in `packages/<name>` and are picked up automatically by the `workspaces` field in the root `package.json`.
Add a reference to the root `tsconfig.json` for each new TypeScript package.

## Releasing

Releases are automated with Changesets and GitHub Actions; see
[CONTRIBUTING.md](CONTRIBUTING.md#release-process).

1. Add a changeset in your PR: `npm run changeset`.
2. After merge, the Release workflow opens a "chore: version packages" PR.
3. Merging that PR publishes the new version to npm with provenance.

## Architecture

The design, the layer model and the decisions behind each rule are in
[docs/architecture/eslint-plugin.md](docs/architecture/eslint-plugin.md).

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for setup, adding rules, CI and the release process.
Everyone taking part is expected to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Author

Created and maintained by David ([@davidpeled](https://github.com/davidpeled)). See [AUTHORS.md](AUTHORS.md)
for contributors and [NOTICE](NOTICE) for third-party acknowledgements.

## License

[MIT](LICENSE) © 2026 David
