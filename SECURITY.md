# Security policy

## Reporting a vulnerability

Please report vulnerabilities privately through GitHub's
[private vulnerability reporting](https://docs.github.com/code-security/security-advisories/guidance-on-reporting-and-writing-information-about-vulnerabilities/privately-reporting-a-security-vulnerability)
on this repository, not in a public issue.

## Supported versions

Only the latest published version of each package receives security fixes.

## Security scanning

`.github/workflows/security.yml` runs on every pull request, on `main` and weekly:

| Scan                                                                      | Fails when                                                                                                |
| ------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------- |
| `npm audit --omit=dev`                                                    | A runtime dependency has a moderate or worse advisory                                                     |
| `npm audit`                                                               | Any dependency has a high or critical advisory                                                            |
| `npm audit signatures`                                                    | A package's registry signature or provenance does not verify                                              |
| License check (`npm run check:licenses`)                                  | A runtime dependency is not permissive, or any dependency is strong copyleft or unlicensed                |
| Dependency review (pull requests)                                         | A PR adds a dependency or action with a high or critical advisory                                         |
| CodeQL (`javascript-typescript`, `python`, `csharp`, `actions`, extended) | Code or workflow findings, shown under Security > Code scanning                                           |
| `pip-audit` (Python plugin)                                               | A package locked in `packages/python-plugin/uv.lock` has a known advisory                                 |
| NuGet audit (C# analyzers)                                                | A NuGet package, direct or transitive, has a known advisory of any severity                               |
| OSV-Scanner                                                               | A package in `package-lock.json`, `uv.lock` or a `packages.lock.json` has an advisory in the OSV database |

Dependabot opens weekly update PRs for npm packages, the Python plugin's uv lock file, the C# analyzers'
NuGet packages and SDK, and GitHub Actions (`.github/dependabot.yml`). The ESLint plugin has a single runtime dependency,
`@typescript-eslint/utils`. The Python plugin has none (flake8 is an optional extra), so the license
check has nothing to cover there. The C# analyzers package has none either: it runs inside the compiler, which
provides Roslyn.

Run the local checks with `npm run audit` and `npm run check:licenses`.
