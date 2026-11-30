# Rule performance baseline (2026-11-30, 8 rules)

Python 3.14.4 on an Apple M1, 7 timed runs per case, medians. Rule time covers everything the plugin does
per file (settings, classification, import resolution and all eight rules) with cold caches; parsing is
done up front and not counted, as flake8 parses once for every plugin. Generated files are 80 lines, the
same as the ESLint benchmark's generated cases. Re-run with
`uv run python bench/run.py --files <n>` and compare.

| Case                            | Files |  Lines | Rules ms / file | Rules ms / 1k lines |
| ------------------------------- | ----: | -----: | --------------: | ------------------: |
| generated 100 files x 80 lines  |   100 |   8000 |           0.139 |                1.74 |
| generated 1000 files x 80 lines |  1000 |  80000 |           0.135 |                1.69 |
| generated 5000 files x 80 lines |  5000 | 400000 |           0.132 |                1.65 |

CI (`python-bench` in `.github/workflows/ci.yml`) runs the 1000-file case and fails above 5 ms per
1,000 lines, the same budget as the ESLint plugin.

The cost is per file, not per line: the rules read the path, the top-level statements and the import
statements, never expression trees. Two optimizations took the first version from 0.21 to 0.13 ms per
file: walking only statement bodies to find imports, and caching directory resolution
(`Path.resolve()` was the costliest call per file).
