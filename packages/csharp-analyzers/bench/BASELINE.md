# Rule performance baseline (2026-11-30, 8 rules)

.NET 10.0.15 on a 4-core Intel Xeon @ 2.10GHz (Linux container), 7 timed runs per case, medians. Rule time is the
analyzer's execution time as Roslyn reports it (`logAnalyzerExecutionTime`): settings, classification, binding the
names the rules look at, and all eight rules, on a fresh compilation each run. Parsing and compilation set-up are
not counted, as the compiler does them for every analyzer. Generated files are 80 lines, the same as the ESLint and
Python benchmarks' generated cases. Re-run with
`dotnet run -c Release --project bench/DomainDrivenDesign.Analyzers.Bench -- --files <n>` and compare.

| Case                            | Files |  Lines | Rules ms / file | Rules ms / 1k lines |
| ------------------------------- | ----: | -----: | --------------: | ------------------: |
| generated 100 files x 80 lines  |   100 |   8000 |           0.623 |                7.78 |
| generated 1000 files x 80 lines |  1000 |  80000 |           0.192 |                2.40 |
| generated 5000 files x 80 lines |  5000 | 400000 |           0.142 |                1.78 |

CI (`csharp-bench` in `.github/workflows/ci.yml`) runs the 1000-file case and fails above 5 ms per 1,000 lines,
the same budget as the other plugins.

About 50 ms per compilation is fixed: the type-name index (every type name in the compilation and its 175
framework references) and the first namespace lookups. That is why the 100-file case costs more per line; it is
paid once per build, not per file. Per file, the cost is about 0.13 ms.

Three optimizations took the first version from 5.3 to 2.4 ms per 1,000 lines:

- binding only names that some type in the compilation has (locals, parameters and members never match), plus
  attributes and invoked members, and binding each name once per file;
- resolving plain `using` namespaces through a per-compilation cache instead of the binder, and caching whether
  a namespace is declared in source (a merged namespace's locations span every reference);
- collecting names with a `CSharpSyntaxWalker` instead of `DescendantNodes()` or `DescendantTokens()`.
