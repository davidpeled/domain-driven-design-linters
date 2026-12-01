# DomainDrivenDesign.Analyzers

[![NuGet](https://img.shields.io/nuget/v/DomainDrivenDesign.Analyzers)](https://www.nuget.org/packages/DomainDrivenDesign.Analyzers)
[![CI](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/davidpeled/domain-driven-design-linters/blob/main/LICENSE)

Roslyn analyzers that enforce Domain-Driven Design architecture boundaries in C#: where code lives, which layer
may depend on which, and that dependencies go through ports.

The C# counterpart of
[`eslint-plugin-domain-driven-design`](https://github.com/davidpeled/domain-driven-design-linters/tree/main/packages/eslint-plugin)
and [`flake8-domain-driven-design`](https://github.com/davidpeled/domain-driven-design-linters/tree/main/packages/python-plugin),
with the same rules, layer model and codes.

> **Pre-1.0.** Until 1.0, a minor version may change what a rule reports or rename a setting (the
> [changelog](https://github.com/davidpeled/domain-driven-design-linters/blob/main/packages/csharp-analyzers/CHANGELOG.md) says so); a patch version only fixes bugs. Rule names and codes stay the same.

## Install

```sh
dotnet add package DomainDrivenDesign.Analyzers
```

The package is a development dependency: it runs inside the compiler and adds nothing to your output. It works in
`dotnet build`, Visual Studio, Rider and VS Code with C# Dev Kit, on the .NET 8 SDK (Roslyn 4.8) or newer.
Problems are compiler warnings (`DDD00N`), so `<TreatWarningsAsErrors>` or a severity setting fails the build on
them.

Step-by-step adoption guide for an existing codebase:
[docs/csharp-analyzers/getting-started.md](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/getting-started.md).
A complete service that passes every rule:
[examples/csharp/ordering-service](https://github.com/davidpeled/domain-driven-design-linters/tree/main/examples/csharp/ordering-service).

With no settings, the rules expect this layout, in one project or one project per layer
(`Ordering.Domain/`, `Ordering.Application/` ...):

```
Domain/           Contracts/ Interfaces/ Errors/ Model/ Events/ Constants/
Application/      Services/ Interfaces/ Policies/ Strategies/ Mappers/ Jobs/ UseCases/
Infrastructure/   any sub-folders (Persistence/Postgres/, Security/, Logging/ ...)
Presentation/     Controllers/ Endpoints/ Middlewares/ Schemas/ Mappers/ Views/
```

Files are classified by their kind, the longest known PascalCase suffix of the file name: `OrderController.cs` is
a `Controller`, `PostgresOrderRepository.cs` a `Repository`, `MoneyValueObject.cs` a `ValueObject`, and
`IOrderRepository.cs` an `Interface`. A file without a known kind is never reported. Tests (`*Tests.cs`, `Tests/`,
`*.Tests` projects), `bin/`, `obj/`, generated code and anything outside the layer folders (`Bootstrap/`,
`Program.cs`) are ignored.

| Layer          | Kinds                                                                                                               |
| -------------- | ------------------------------------------------------------------------------------------------------------------- |
| domain         | Contract, Interface, Error, Exception, Entity, ValueObject, Aggregate, Event, Constants                             |
| application    | Service, UseCase, Policy, Strategy, Mapper, Job, Interface, Constants                                               |
| infrastructure | Repository, Adapter, Gateway, Factory, Resolver, Migrator, HealthCheck, Config, Strategy, Mapper, Client, Constants |
| presentation   | Controller, Router, Middleware, Schema, Builder, Mapper, View, Constants                                            |

## Rules

| Code   | Rule                                                                                                                                                     | What it checks                                                                        |
| ------ | -------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------- |
| DDD001 | [file-in-correct-layer](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/file-in-correct-layer.md)       | Each file kind lives in the layer that owns it                                        |
| DDD002 | [allowed-layer-subfolders](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/allowed-layer-subfolders.md) | Only the configured sub-folders directly inside a layer                               |
| DDD003 | [layer-imports](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/layer-imports.md)                       | Dependencies point inward, toward the domain                                          |
| DDD004 | [no-framework-in-domain](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/no-framework-in-domain.md)     | The domain depends only on an allow-list of namespaces                                |
| DDD005 | [service-implements-port](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/service-implements-port.md)   | Services, repositories, adapters, gateways, resolvers and strategies implement a port |
| DDD006 | [depend-on-ports](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/depend-on-ports.md)                   | Application and presentation depend on ports, not implementations                     |
| DDD007 | [ports-types-only](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/ports-types-only.md)                 | Port files hold interfaces, delegates and data shapes only                            |
| DDD008 | [no-layer-barrels](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/no-layer-barrels.md)                 | No `global using` directives inside a layer                                           |

`DDD000` is reported at the top of each file when a `ddd.*` setting cannot be used.

## Settings

Every key is optional. Put them in a `.globalconfig` file next to the project (or in any folder above it):

```ini
is_global = true

ddd.root = ..                                # where layer folders are searched (default: the project's parent folder)
ddd.first_party = Ordering                   # first-party namespaces (default: the assembly name's first segment)
ddd.interface_prefix = I                     # empty turns off "IName.cs is an Interface"

ddd.layers.presentation.folder = Api         # rename a layer folder
ddd.layers.presentation.extra_kinds = Endpoint
ddd.layers.presentation.extra_subfolders = GraphQL
ddd.layers.infrastructure.subfolders = any   # or a list; kinds = ... replaces the kinds
ddd.layers.presentation.enabled = false      # turn a layer off

ddd.rules.no-framework-in-domain.allow = NodaTime

dotnet_diagnostic.DDD003.severity = error    # the usual Roslyn severity keys
```

Each rule's options are listed on its doc page. Suppress one problem with `#pragma warning disable DDD004` or
`[SuppressMessage("DomainDrivenDesign", "DDD004")]`.

## License

MIT. See [LICENSE](https://github.com/davidpeled/domain-driven-design-linters/blob/main/packages/csharp-analyzers/LICENSE) and [NOTICE](https://github.com/davidpeled/domain-driven-design-linters/blob/main/packages/csharp-analyzers/NOTICE).
