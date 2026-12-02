## What and why

<!-- What does this PR change, and why? Link the issue if there is one. -->

## Checklist

- [ ] `npm run check` passes locally
- [ ] Changeset added (`npm run changeset`, or `npx changeset add --empty` if nothing ships)
- [ ] Python or C# change: entry under `## Unreleased` in that package's `CHANGELOG.md`
- [ ] Or nothing users would notice ships: `no-changelog` label (CI requires one of these when a package's published files change)
- [ ] New or changed rule: tests (valid and invalid), doc page, README rules table, violation fixture in `examples/typescript/ordering-service-violations/src/`
- [ ] New or changed rule: `npm run bench` re-run and compared with `packages/eslint-plugin/bench/BASELINE.md`
- [ ] Layout defaults stay overridable through `settings.ddd`
