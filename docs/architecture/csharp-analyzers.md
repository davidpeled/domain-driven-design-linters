# C# analyzers: design

Status: implemented in `packages/csharp-analyzers` (2026-11-30), version 0.1.0, not yet published to
nuget.org ([TODO](../../README.md#todo-publish-the-c-analyzers-to-nugetorg)).
How to adopt it in a project: [docs/csharp-analyzers/getting-started.md](../csharp-analyzers/getting-started.md).

`DomainDrivenDesign.Analyzers` brings the rules of [`eslint-plugin-domain-driven-design`](eslint-plugin.md) and
[`flake8-domain-driven-design`](python-plugin.md) to C#: it enforces where code lives in a DDD codebase and that
dependencies go through ports. The layers, the rules and the reasons behind them are the same; this document
covers only what changes for C# and why. Read [eslint-plugin.md](eslint-plugin.md) first.

## Goals

- Same eight rules, same layer model, same defaults where C# allows it, and the same codes as the Python
  plugin (`DDD001` to `DDD008`), so a team running both reads the same IDs.
- Runs wherever the C# compiler runs: `dotnet build`, Visual Studio, Rider, VS Code (C# Dev Kit) and CI, with
  no extra tool. Problems show up as ordinary compiler warnings.
- Every layout default stays overridable, through `.globalconfig` keys.
- Installs as a development dependency only: nothing is added to the user's runtime output.

Non-goals: a standalone CLI (the compiler is the CLI), code fixes (moving a file or introducing a port is a
design decision, not a mechanical edit), and checks that need the whole solution at once (see
[Limits](#limits)).

## Host and packaging

| Concern      | Choice                                                                                                     |
| ------------ | ---------------------------------------------------------------------------------------------------------- |
| Engine       | Roslyn `DiagnosticAnalyzer`, one analyzer that runs the eight rules over each file's syntax tree and model |
| Target       | `netstandard2.0` (required for analyzers), built against `Microsoft.CodeAnalysis.CSharp` 4.8               |
| Hosts        | .NET 8 SDK (Roslyn 4.8) and newer, Visual Studio 2022 17.8+, Rider, C# Dev Kit                             |
| Runtime deps | none: the compiler provides Roslyn, and the package sets `DevelopmentDependency`                           |
| Settings     | `ddd.*` keys in a global analyzer config (`.globalconfig`), plus MSBuild's `ProjectDir`                    |
| Dev tooling  | .NET 10 SDK, xUnit, coverlet (line and branch thresholds), `dotnet format`, warnings as errors             |
| Package      | `DomainDrivenDesign.Analyzers` on nuget.org, assembly and root namespace `DomainDrivenDesign.Analyzers`    |
| Release      | Planned: nuget.org trusted publishing (OIDC) from a `release-csharp.yml` workflow, on a `csharp-v*` tag    |

Roslyn 4.8 is the compiler of the .NET 8 SDK and Visual Studio 2022 17.8. .NET 8 reached end of support in
November 2026, but many projects still build with it, and newer compilers load older analyzers, so building
against 4.8 keeps the analyzer usable everywhere. The tests run on .NET 10, the current LTS, and compile against
Roslyn 4.8, so a call to an API newer than the floor fails the build.

## Repository layout

```
packages/csharp-analyzers/
  DomainDrivenDesign.Analyzers.sln
  Directory.Build.props        shared build settings (nullable, warnings as errors, lock files)
  Directory.Packages.props     central package versions
  src/DomainDrivenDesign.Analyzers/
    DddAnalyzer.cs             the DiagnosticAnalyzer: loads settings, classifies, runs the rules
    Settings.cs                defaults and `ddd.*` loading (the counterpart of settings.py)
    Layers.cs                  file and namespace classification, cached per path
    Dependencies.cs            the types and namespaces a file depends on
    CompilationIndex.cs        per-compilation type-name and namespace lookups that keep binding cheap
    Rules/                     one class per rule, registered in Rules/RuleRegistry.cs
    build/                     DomainDrivenDesign.Analyzers.props, shipped in the package
  tests/DomainDrivenDesign.Analyzers.Tests/
    Rules/                     one test class per rule, valid and invalid cases
    PackageTests.cs            every rule has a doc, a test class and a README row
    ExamplesTests.cs           analyzes examples/csharp/*
  bench/                       rule benchmark and its baseline
docs/csharp-analyzers/rules/   one doc page per rule
examples/csharp/
  ordering-service/            passes every rule
  ordering-service-violations/ one file per rule, headed `// expect: DDD00N`
```

`packages/csharp-analyzers` is not an npm workspace. The root `npm run check` stays JavaScript-only; C# has
its own gate (see [CI](#ci)).

## Layers

Same four layers, same default sub-folders, same "everything else is outside the rules" boundary
(`Bootstrap/`, `Program.cs`, tests). Folders and kinds compare without case, `-`, `_` or `.`, so the usual
PascalCase folders (`Domain/`, `UseCases/`) match the defaults as written in the other plugins. Kinds are
written in PascalCase:

| Layer          | Default kinds                                                                                                       |
| -------------- | ------------------------------------------------------------------------------------------------------------------- |
| domain         | Contract, Interface, Error, Exception, Entity, ValueObject, Aggregate, Event, Constants                             |
| application    | Service, UseCase, Policy, Strategy, Mapper, Job, Interface, Constants                                               |
| infrastructure | Repository, Adapter, Gateway, Factory, Resolver, Migrator, HealthCheck, Config, Strategy, Mapper, Client, Constants |
| presentation   | Controller, Router, Middleware, Schema, Builder, Mapper, View, Constants                                            |

`Exception` is added to the domain kinds: .NET names exceptions `*Exception` (CA1710), so the counterpart of
`domain_error.py` is `DomainException.cs`. The TS-only presentation kinds `modal` and `tab` are left out, as in
Python.

Ignored files: anything under `bin/` or `obj/` (generated `GlobalUsings.g.cs`, `AssemblyInfo.cs`), generated
code as Roslyn defines it (`*.g.cs`, `*.designer.cs`, `<auto-generated>` headers), files named `*Tests.cs` or
`*Test.cs`, and anything under a test folder or test project (`Tests/`, `Test/`, `Ordering.Domain.Tests/`).

## Decisions

### Files are classified by a PascalCase suffix

C# names a file after the type it holds, in PascalCase. The kind is the **longest known kind made of the last
words of the file name**:

| File                         | Kind          |
| ---------------------------- | ------------- |
| `OrderService.cs`            | Service       |
| `InMemoryOrderRepository.cs` | Repository    |
| `MoneyValueObject.cs`        | ValueObject   |
| `DbHealthCheck.cs`           | HealthCheck   |
| `OrderNotFoundException.cs`  | Exception     |
| `IOrderRepository.cs`        | Interface     |
| `Constants.cs`               | Constants     |
| `Order.cs`                   | none, ignored |

Words split at lower-to-upper case changes and before the last capital of an acronym (`HTTPServerBuilder` is
`HTTP Server Builder`). Only the part before the first dot counts, so partial-class files
(`OrderService.Logging.cs`) keep their kind. At least one word must come before the kind: `Service.cs` has no
kind. As in TS and Python, a file with no known kind is never reported, so adoption does not require renaming
everything at once.

### Interfaces are recognised by the `I` prefix

.NET names every interface `I` + PascalCase (`IOrderRepository`), so a file named that way is of kind
`Interface`, whatever its last word is. Without this, `IOrderRepository.cs` would be a `Repository` and land in
the wrong layer. The prefix is configurable (`ddd.interface_prefix`, empty to turn it off). This settles the
open question in the Python design for C#: ports take the `I` prefix, implementations take the role name
(`OrderService : IOrderService`).

### Layer folders are found under a root, and project folders count

Two layouts are common in .NET: one project with layer folders (`Ordering/Domain/Model/`), and one project per
layer (`Ordering.Domain/Model/`, the Clean Architecture template). The layer folder is the **innermost folder
under the root whose name, or whose last dot-separated part, matches a layer**: `Ordering.Domain` is the domain
layer, `Ordering/Domain` too, and so is `Acme.Sales.Domain` whatever the length of the prefix. Nested bounded contexts (`Ordering/Billing/Domain/`) resolve to their own layers.

The root defaults to the **parent of the project folder** (`build_property.ProjectDir`, which the package makes
visible to the analyzer), so the project folder itself can be a layer. `ddd.root` overrides it, relative to the
project folder. Paths above the root never match, so a checkout under `/home/domain/` does not turn everything
into domain code.

### Dependencies are type references, not only `using` directives

TypeScript and Python check imports. A C# `using` imports a namespace, and code can also reach a type through
a fully qualified name, a `global using` in another file or an enclosing namespace. The analyzer therefore
reads the semantic model and checks what a file **depends on**:

- every `using`, `using static` and `using Alias = ...` directive in the file, as a namespace or type;
- every type the file names (in declarations, `new`, casts, attributes, `typeof`, static calls, generic
  arguments), plus the type that declares an extension method the file calls;
- each type once per file, at its first reference. When a `using` directive of the same file imports the
  type's namespace and that directive is already reported by the same rule, the type is not reported again,
  so `using Ordering.Infrastructure.Persistence;` gives one problem, not one per type used.

`var`, members, locals and inferred types are not dependencies: like an import, a dependency is something the
file names. Unused `using` directives count, as unused imports do in the other plugins.

### Targets are classified by their file, or by their namespace

A dependency's layer comes from:

1. **its source file**, when the type is declared in the project being compiled (classified like any file);
2. **its namespace and name** otherwise: a type from a referenced project (`Ordering.Application` referencing
   `Ordering.Domain`), a namespace in a `using`, or a name the compiler cannot resolve. The innermost namespace
   segment that matches a layer gives the layer, the segments after it give the folders, and the type name
   gives the kind.

The second path relies on the .NET convention that namespaces follow folders (IDE0130), which the example
service and the templates follow. It is what lets `layer-imports` work across projects, where the
compiler already stops some cycles but not, for example, `Ordering.Web` referencing `Ordering.Infrastructure`
for registration and then using its repositories in controllers.

A namespace is **first-party** when the project declares it in source or when its first segment is in
`ddd.first_party`, which defaults to the first segment of the assembly name (`Ordering` for
`Ordering.Application`). Everything else (`System.*`, `Microsoft.*`, NuGet packages) is external.

### Ports are interfaces, and implementations implement them

A port is an interface (or an abstract class) declared in a port file: a file in an `Interfaces/` folder or of
kind `Interface`. C# interfaces are nominal, so `DDD005` (service-implements-port) is the TS rule unchanged: each
class, record or struct in a service, repository, adapter, gateway, resolver or strategy file must implement
such an interface, directly or through a base class. Abstract classes are ports themselves and are not checked.
Static classes are reported: a static `OrderService` is a concrete dependency nobody can replace.

`DDD006` (depend-on-ports) uses the type information the other plugins do not have: a dependency on a type of a
port kind is reported only when that type is a concrete class, record or struct. An interface named
`IOrderRepository` is never reported, whatever file it lives in.

### Ports hold types only

Mirrors `ports-types-only`. In a port file, allowed declarations are:

- `using` directives and namespaces;
- interfaces whose members have no body (no default interface implementations, no static members with a
  body, no constants or fields);
- abstract classes whose members are abstract, auto-properties or bodiless;
- delegates;
- data shapes: records, classes and structs that hold only properties without accessor bodies (auto-properties,
  with or without initializers), instance fields and positional record parameters, the counterpart of Python's
  dataclass shapes.

Everything else is reported: methods, constructors and operators with a body, constants and static fields,
enums (a set of values, so they belong in `Contracts/`, as TS reports `enum`), and top-level statements. TS and
Python allow type guards; C# has no type guards (pattern matching refines types without a helper), so
`allow_type_guards` has no counterpart.

### The domain allows a small, pure part of the base class library by default

The rule stays an allow-list. A C# domain cannot be written without `System` (`Guid`, `DateTime`, `decimal`,
exceptions) and the generic collections, so the default allow-list is a short set of pure namespaces:

`System`, `System.Collections.Generic`, `System.Collections.Immutable`, `System.Collections.ObjectModel`,
`System.Collections.Frozen`, `System.Linq`, `System.Text`, `System.Text.RegularExpressions`,
`System.Globalization`, `System.Numerics`, `System.Diagnostics.CodeAnalysis`, `System.Threading.Tasks`,
`System.Threading.CancellationToken`.

An entry is a namespace (its types only, not its sub-namespaces), a namespace followed by `.*` (it and every
namespace below it) or a full type name. `System.Threading.Tasks` and `CancellationToken` are there because
ports in the domain are asynchronous in idiomatic C# (`Task<Order?> FindAsync(OrderId id, CancellationToken
ct)`).

`System` holds both pure types and ambient I/O, so a default **deny** list takes these back out:
`System.Console`, `System.Environment`, `System.AppContext`, `System.AppDomain`, `System.GC`, `System.Random`.
Everything else is reported, including `System.IO`, `System.Net.*`, `System.Text.Json`, `System.Data`,
`System.ComponentModel.DataAnnotations` (validation attributes are a presentation concern),
`Microsoft.Extensions.*`, `Microsoft.EntityFrameworkCore` and every NuGet package. `DateTime.Now` and
`Guid.NewGuid()` stay legal: reading the clock or generating IDs belongs behind a port, which is a review
concern, not a lint one, the same call as Python's `uuid`.

### `global using` directives inside a layer are barrels

C# has no index files, so `no-layer-barrels` targets what does the same job: a `global using` makes a namespace
visible in every file of the project, hiding where a type comes from and which layer depends on which, the way
`export * from` and re-exporting `__init__.py` files do. Each `global using` directive in a file inside a layer
is reported. A `GlobalUsings.cs` at the project root (outside the layers) is allowed, as a root `index.ts` is;
the compiler-generated implicit usings live in `obj/` and are ignored. Every file still has its dependencies
checked, so a global using cannot be used to hide a layer violation from `DDD003`.

### Rule codes

The Python codes, so a rule has one ID everywhere C# and Python plugins are used together:

| Code   | Rule                     | Reads                                         |
| ------ | ------------------------ | --------------------------------------------- |
| DDD001 | file-in-correct-layer    | path                                          |
| DDD002 | allowed-layer-subfolders | path                                          |
| DDD003 | layer-imports            | dependencies                                  |
| DDD004 | no-framework-in-domain   | dependencies                                  |
| DDD005 | service-implements-port  | type declarations, their interfaces and bases |
| DDD006 | depend-on-ports          | dependencies and their type kind              |
| DDD007 | ports-types-only         | type declarations and members in port files   |
| DDD008 | no-layer-barrels         | `global using` directives                     |

`DDD000` is reported when a `ddd.*` setting cannot be used (unknown key, bad value), at the top of each analyzed
file, with a message naming the key, instead of throwing inside the compiler.

Codes never change meaning and are never reused. Path-only problems are reported on the first line of the file.
All rules are warnings by default; their severity is set like any other analyzer's
(`dotnet_diagnostic.DDD003.severity = error`), and `#pragma warning disable DDD003` and `[SuppressMessage]`
work as usual. Each diagnostic links to its doc page.

Dependency direction for DDD003 is unchanged: domain depends on no other layer; application depends on domain;
infrastructure depends on domain and only `Application/Interfaces`; presentation depends on application and
domain, never infrastructure.

## Configuration

C# analyzers read settings from analyzer config files. The plugin reads `ddd.*` keys from the **global**
options, so they go in a `.globalconfig` file (the SDK picks one up from the project folder or any folder
above it) and apply to the whole project, as `[tool.ddd]` does. Keys mirror `settings.ddd` in `snake_case`;
lists are comma-separated:

```ini
is_global = true

ddd.root = ..                                # where layer folders are searched (default: the project's parent folder)
ddd.first_party = Ordering, Acme.SharedKernel  # namespaces that count as first-party (default: the assembly's first segment)
ddd.interface_prefix = I                     # file names that mark an interface (empty: off)

ddd.layers.presentation.folder = Api         # rename a layer folder
ddd.layers.presentation.extra_kinds = Endpoint, Validator
ddd.layers.presentation.extra_subfolders = GraphQL
ddd.layers.infrastructure.subfolders = Persistence, Messaging   # or "any"
ddd.layers.presentation.enabled = false      # turn a layer off
ddd.layers.reporting.kinds = Report          # any other name defines a new layer
ddd.layers.reporting.subfolders = Reports

ddd.rules.layer-imports.allow.domain = domain, application/interfaces
ddd.rules.no-framework-in-domain.allow = NodaTime, Acme.Primitives.*
ddd.rules.no-framework-in-domain.allow_stdlib = System.Text.Json
ddd.rules.service-implements-port.kinds = Service, Repository, Adapter, Gateway

dotnet_diagnostic.DDD003.severity = error    # standard Roslyn severity keys
```

Analyzer config keys are case-insensitive. Rule options use the same names as the Python options. Setting a
rule's severity to `none` turns it off.

## How the rules work

The analyzer registers one compilation-start action. It loads the settings once per compilation (cached per
set of options, so the IDE does not reload them on every keystroke), then registers one semantic-model action:
for each file it classifies the path once (cached per path), returns at once for files outside every layer, and
otherwise runs the rules. The import rules share one `Dependencies` pass per file that walks names and `using`
directives. Binding is the costly part, so a name is bound only when some type in the compilation or its
references has that name (a per-compilation index; locals, parameters and members never match), when it is an
attribute or when it is an invoked member that may be an extension method, and each name is bound once per file.
Plain `using` namespaces are resolved from a per-compilation cache instead of the binder. `DDD001`, `DDD002` and
`DDD008` need no binding at all. The analyzer costs about 0.19 ms per file on 80-line files (2.4 ms per 1,000
lines), plus about 50 ms once per compilation for the index; see `packages/csharp-analyzers/bench/BASELINE.md`.

Rule code never parses paths or namespaces directly; it uses the classification, as in the other plugins.
Generated code is skipped (`GeneratedCodeAnalysisFlags.None`) and the analyzer runs concurrently.

## Example service

`examples/csharp/ordering-service/` is the same ordering service as the TypeScript and Python examples, as an
ASP.NET Core minimal API (the shared framework only, no NuGet packages):

```
Domain/
  Contracts/OrderContract.cs                 records and an enum
  Errors/DomainException.cs                  domain exceptions with stable codes
  Interfaces/                                ports: IOrderRepository, IClock, IIdGenerator
  Model/OrderEntity.cs                       the Order aggregate
  Model/MoneyValueObject.cs                  a value object
Application/
  Interfaces/                                IOrderService, IOrderNotifier
  Services/OrderService.cs                   OrderService : IOrderService
  Policies/OrderSizePolicy.cs
Infrastructure/
  Persistence/InMemory/InMemoryOrderRepository.cs
  Runtime/SystemClockAdapter.cs, GuidIdGeneratorAdapter.cs
  Notifications/LoggingOrderNotifierAdapter.cs
  Config/EnvironmentConfig.cs
Presentation/
  Controllers/OrderController.cs
  Endpoints/OrderRouter.cs
  Middlewares/ErrorHandlerMiddleware.cs
  Schemas/PlaceOrderSchema.cs
  HttpServerBuilder.cs
Bootstrap/CompositionRoot.cs
Program.cs
```

`Infrastructure/Runtime/` stands in for Python's `system/`: a folder named `System` would create a
`Ordering.Infrastructure.System` namespace that hides `System` inside the project.

`examples/csharp/ordering-service-violations/` holds one file per rule, each starting with `// expect: DDD00N`,
and a few clean files they depend on so the project compiles. `ExamplesTests` analyzes both projects in
process and expects zero problems from the service, exactly the `expect` codes from each violation file, nothing
from the other files, and a violation file for every rule. CI also builds the service with the analyzer
attached and warnings as errors, which tests the packaged `build/` props and the real compiler host.

## CI

- A `csharp` job in `ci.yml`: restore in locked mode, `dotnet format --verify-no-changes`, build with warnings
  as errors (nullable, the .NET analyzers at `latest-recommended` and the Roslyn analyzer-author rules), which
  also builds the example service with the analyzer attached and every DDD rule as an error, tests on .NET 10
  under coverlet (95% line and 95% branch coverage), `dotnet pack` and a package-size budget (60 kB). Added to
  the `PR checks` aggregate.
- A `csharp-bench` job runs the benchmark on 1,000 generated files and fails above 5 ms of rule time per 1,000
  lines, the budget of the other plugins. Baseline: `packages/csharp-analyzers/bench/BASELINE.md`.
- `security.yml`: a `NuGet audit` job (NuGetAudit on restore with every advisory level an error, plus
  `dotnet list package --vulnerable --include-transitive`); CodeQL gains `csharp`; OSV-Scanner already scans
  every lock file recursively and picks up `packages.lock.json`; Dependabot updates NuGet packages weekly.
- Changesets is npm-only. C# releases are versioned in the analyzer's `.csproj`, noted in
  `packages/csharp-analyzers/CHANGELOG.md`. Publishing comes in a later change: a `release-csharp.yml`
  workflow on a `csharp-v*` tag (trusted publishing, a `nuget` environment), mirroring `release-python.yml`.
- No license gate for C#: the package redistributes nothing (Roslyn comes from the compiler).

## Limits

- One file at a time, as with ESLint and flake8: "this folder must exist" checks are out of scope.
- Classification of types from other projects and of `using` directives relies on namespaces following
  folders. A project that breaks IDE0130 gets imprecise `DDD003`/`DDD006` results for cross-project
  dependencies; same-project dependencies are classified by their file and are not affected.
- Reflection, `Activator.CreateInstance`, `Type.GetType("...")`, DI registration by convention and source
  generators are not seen.
- `var`, inferred lambda parameters and members reached through an allowed type do not count as dependencies:
  `order.Repository.Save()` depends on the type of `Repository` without naming it. The type of a constructor
  parameter or field is named, so constructor injection, the usual path, is covered.
- The composition root stays the only place that knows concrete classes, and that is not checked.

## Rollout

All eight rules shipped together in 0.1.0 with docs, tests and violation fixtures. Remaining before the first
nuget.org release: the release workflow, the one-time trusted-publishing setup, then a `csharp-v0.1.0` tag (see the
README checklist).

## Open questions

- Should the analyzers ship code fixes for the mechanical cases (`DDD008`: replace a `global using` with local
  `using` directives in the files that need them)?
- Should `Exception` stay a domain-only kind? Infrastructure code often defines its own exceptions
  (`PaymentGatewayException`); today that needs `ddd.layers.infrastructure.extra_kinds = Exception`.
- Should a SARIF report (`<ErrorLog>`) be wired into the GitHub workflow example so problems show in code
  scanning?
