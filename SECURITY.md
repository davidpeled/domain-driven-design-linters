# Security policy

## Reporting a vulnerability

Please report vulnerabilities privately through GitHub's
[private vulnerability reporting](https://docs.github.com/code-security/security-advisories/guidance-on-reporting-and-writing-information-about-vulnerabilities/privately-reporting-a-security-vulnerability)
on this repository, not in a public issue.

## Supported versions

Only the latest published version of each package receives security fixes.

## Security scanning

`.github/workflows/security.yml` runs on every pull request, on `main` and weekly:

| Scan                                                             | Fails when                                                                                 |
| ---------------------------------------------------------------- | ------------------------------------------------------------------------------------------ |
| `npm audit --omit=dev`                                           | A runtime dependency has a moderate or worse advisory                                      |
| `npm audit`                                                      | Any dependency has a high or critical advisory                                             |
| `npm audit signatures`                                           | A package's registry signature or provenance does not verify                               |
| License check (`npm run check:licenses`)                         | A runtime dependency is not permissive, or any dependency is strong copyleft or unlicensed |
| Dependency review (pull requests)                                | A PR adds a dependency or action with a high or critical advisory                          |
| CodeQL (`javascript-typescript`, `actions`, `security-extended`) | Code or workflow findings, shown under Security > Code scanning                            |
| OSV-Scanner                                                      | A package in `package-lock.json` has an advisory in the OSV database                       |

Dependabot opens weekly update PRs for npm packages and GitHub Actions (`.github/dependabot.yml`).
The published plugin has a single runtime dependency, `@typescript-eslint/utils`.

Run the local checks with `npm run audit` and `npm run check:licenses`.
