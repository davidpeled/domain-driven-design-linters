---
name: setup-ddd-csharp
description: Add the DomainDrivenDesign.Analyzers NuGet package to a .NET solution, map its folders and projects to the analyzers' layers in .globalconfig, and set the DDD diagnostic severity the user chooses (error recommended). Use when the user wants to enforce Domain-Driven Design layer boundaries in C#, or to change how strictly DDD001 to DDD008 fail the build.
argument-hint: "[error|warning|suggestion]"
---

# Set up the DDD Roslyn analyzers

[`DomainDrivenDesign.Analyzers`](https://www.nuget.org/packages/DomainDrivenDesign.Analyzers) checks that a C#
codebase follows a layered Domain-Driven Design layout (codes `DDD001` to `DDD008`). It runs inside the
compiler, so `dotnet build`, Visual Studio, Rider and VS Code report problems with no extra tool. Full guide:
https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/getting-started.md

Work through the steps in order. Every step should leave the build working.

## 1. Choose the severity

The analyzers report at `warning` by default. If the user already named a level (in their request or as an
argument), use it. Otherwise ask once, and recommend **error**:

| Level        | What happens                                                | When to pick it                                        |
| ------------ | ----------------------------------------------------------- | ------------------------------------------------------ |
| `error`      | A violation fails `dotnet build`, in CI and locally.        | Recommended: architecture rules only help if enforced. |
| `warning`    | Shown in the build output and the editor; the build passes. | Adopting the rules in a large codebase step by step.   |
| `suggestion` | Shown in the editor only.                                   | Exploring the rules.                                   |

Single codes can be set to `none` while they are being fixed, whichever level is picked.

## 2. Inspect the solution

- **SDK**: the analyzers need the .NET 8 SDK or newer (`dotnet --version`, `global.json`).
- **Projects**: find every project that holds layer code. A solution with one project per layer
  (`Acme.Sales.Domain`, `Acme.Sales.Application` ...) needs the package in all of them.
- **Central package management**: if `Directory.Packages.props` exists with
  `ManagePackageVersionsCentrally`, the version goes there and the reference has no `Version`.
- **Existing config**: look for a `Directory.Build.props`, a `.globalconfig` and `.editorconfig` at the
  repository root, and for `TreatWarningsAsErrors`.
- **Layout**: list the layer folders and project names. The defaults are below; note every difference.

## 3. Install

Prefer one reference in `Directory.Build.props` at the repository root, so every project gets it (create the
file if there is none, or add an `ItemGroup` to the existing one). Use the latest version from
https://www.nuget.org/packages/DomainDrivenDesign.Analyzers:

```xml
<Project>
  <ItemGroup>
    <PackageReference Include="DomainDrivenDesign.Analyzers" Version="<latest>" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

With central package management, put `<PackageVersion Include="DomainDrivenDesign.Analyzers" Version="<latest>" />`
in `Directory.Packages.props` and drop `Version` from the reference. For a single project,
`dotnet add package DomainDrivenDesign.Analyzers` is enough. Then `dotnet restore`; if the repository uses lock
files (`packages.lock.json`), they change too.

## 4. Set the severity

Write the level in a `.globalconfig` at the repository root (create it with `is_global = true` if missing).
The analyzers read their settings from global options only, so use `.globalconfig`, not `.editorconfig`, for
the `ddd.*` keys below. Severity lines work in either; keep them next to the `ddd.*` keys:

```ini
is_global = true

# DDD analyzers: error fails the build
dotnet_diagnostic.DDD000.severity = error   # a ddd.* setting is misspelt or invalid
dotnet_diagnostic.DDD001.severity = error
dotnet_diagnostic.DDD002.severity = error
dotnet_diagnostic.DDD003.severity = error
dotnet_diagnostic.DDD004.severity = error
dotnet_diagnostic.DDD005.severity = error
dotnet_diagnostic.DDD006.severity = error
dotnet_diagnostic.DDD007.severity = error
dotnet_diagnostic.DDD008.severity = error
```

Use the chosen level in place of `error`. For `warning`, the lines can be left out (it is the default), but
writing them makes the choice visible. If the project sets `TreatWarningsAsErrors`, tell the user that warnings
already fail its build.

## 5. Map the layout

With no settings, the analyzers expect these folders, inside one project or as one project per layer
(`<Prefix>.Domain`, `<Prefix>.Application` ...):

```
Domain/           Contracts/ Interfaces/ Errors/ Model/ Events/ Constants/
Application/      Services/ Interfaces/ Policies/ Strategies/ Mappers/ Jobs/ UseCases/
Infrastructure/   any sub-folders
Presentation/     Controllers/ Endpoints/ Middlewares/ Schemas/ Mappers/ Views/
```

Files are classified by their PascalCase suffix (`OrderService.cs`, `PostgresOrderRepository.cs`,
`IOrderRepository.cs`); namespaces are expected to follow folders. Code outside the layer folders
(`Program.cs`, `Bootstrap/`) is not checked.

If the names differ, add `ddd.*` keys to the same `.globalconfig` instead of renaming:

```ini
ddd.layers.presentation.folder = Api
ddd.layers.presentation.extra_kinds = Endpoint
ddd.layers.application.extra_kinds = Command, Query, Handler
ddd.layers.application.extra_subfolders = Commands, Queries, Handlers
ddd.first_party = Acme.SharedKernel
```

Every rule's options are on its page:
https://github.com/davidpeled/domain-driven-design-linters/tree/main/docs/csharp-analyzers/rules

## 6. Build and report

Run `dotnet build`. Then tell the user:

- the level you set and where (file and lines);
- how many `DDD` diagnostics were reported, grouped by code (a `DDD000` means a `ddd.*` key needs fixing);
- any settings you added to match their layout, and anything you could not map.

Do not fix the reported problems or move files unless the user asks: they are architecture decisions. With
`error`, the build now fails until they are fixed, so say so plainly. If there are many, suggest adopting the
codes in this order, with the rest at `none`: `DDD001`, `DDD002` (moves only), `DDD008`, `DDD004`, `DDD003`,
then `DDD007`, `DDD005`, `DDD006`.
