# DomainDrivenDesign.Analyzers

## Unreleased

## 0.1.1

### Patch Changes

- nuget.org package page: a fuller description (the four layers, the eight rules, where they report, how to configure) and more search tags. No change to the rules.

## 0.1.0

### Minor Changes

- First release: the eight rules of `eslint-plugin-domain-driven-design` and `flake8-domain-driven-design` for C#, as Roslyn analyzers with the same names and codes (`DDD001` to `DDD008`): `file-in-correct-layer`, `allowed-layer-subfolders`, `layer-imports`, `no-framework-in-domain`, `service-implements-port`, `depend-on-ports`, `ports-types-only` and `no-layer-barrels`.
- Configured through `ddd.*` keys in `.globalconfig`; runs in `dotnet build`, Visual Studio, Rider and VS Code on the .NET 8 SDK (Roslyn 4.8) or newer.
