# Adding the DDD analyzers to a C# repository

This guide takes an existing .NET codebase from "no checks" to "architecture enforced in CI" with
[`DomainDrivenDesign.Analyzers`](../../packages/csharp-analyzers). Every step leaves the build green, so you can
stop at any point and keep what you have.

You need the .NET 8 SDK or newer (Visual Studio 2022 17.8+, Rider or VS Code with C# Dev Kit for the editor).

## 1. Install

Add the package to every project that holds layer code. In a solution with one project per layer, add it to all
of them, or once in a `Directory.Build.props` at the repository root:

```sh
dotnet add package DomainDrivenDesign.Analyzers
```

```xml
<!-- Directory.Build.props: every project gets the analyzers -->
<Project>
  <ItemGroup>
    <PackageReference Include="DomainDrivenDesign.Analyzers" Version="0.1.0" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

The package is a development dependency: it runs in the compiler and adds nothing to your build output or to the
dependencies of a package you publish.

## 2. See where you stand

Build once:

```sh
dotnet build
```

Problems are ordinary compiler warnings, `path(line,col): warning DDD00N: message`, and show inline in the editor.
Nothing is reported for files the analyzers cannot classify, so a codebase that does not follow the layout yet
produces few or no warnings. That is expected: the rules switch on file by file as the code moves into the layout.

Each rule has a page under [rules/](rules), linked from the warning itself.

## 3. Map your layout

With no settings, the analyzers expect:

```
Domain/           Contracts/ Interfaces/ Errors/ Model/ Events/ Constants/
Application/      Services/ Interfaces/ Policies/ Strategies/ Mappers/ Jobs/ UseCases/
Infrastructure/   any sub-folders
Presentation/     Controllers/ Endpoints/ Middlewares/ Schemas/ Mappers/ Views/
```

Layer folders are found anywhere under the parent of the project folder, so both common layouts work:

```
src/Ordering/Domain/Model/OrderEntity.cs           one project, layer folders inside it
src/Ordering.Domain/Model/OrderEntity.cs           one project per layer (Clean Architecture template)
src/Acme.Sales.Domain/Model/OrderEntity.cs         the same with a longer prefix: the last part names the layer
src/Ordering/Billing/Domain/Model/Invoice.cs       nested bounded contexts get their own layers
```

With one project per layer, name each folder and project `<Prefix>.<Layer>` (`Acme.Sales.Domain/Acme.Sales.Domain.csproj`,
`Acme.Sales.Application`, `Acme.Sales.Infrastructure`, `Acme.Sales.Presentation`) and keep the namespaces matching
(`Acme.Sales.Infrastructure.Persistence`). Types from the referenced projects are then placed in their layers by
namespace, so `Acme.Sales.Presentation` using a concrete class from `Acme.Sales.Infrastructure` is reported.

Code outside the layer folders (`Program.cs`, `Bootstrap/`, `DependencyInjection.cs` at the project root) is not
checked. That is where the composition root goes: the one place that builds concrete classes and wires them
together.

Files are classified by their PascalCase suffix: `OrderService.cs` is a service, `PostgresOrderRepository.cs` a
repository, `MoneyValueObject.cs` a value object, `IOrderRepository.cs` an interface. A file with no known suffix
(`Order.cs`) is never reported. Namespaces are expected to follow folders (IDE0130), which is how types from other
projects are classified.

If your names differ, change the settings instead of renaming everything. Settings are keys in a `.globalconfig`
file next to the project or in any folder above it (one at the repository root covers every project):

```ini
is_global = true

ddd.layers.presentation.folder = Api              # your presentation layer is called Api/
ddd.layers.presentation.extra_kinds = Endpoint    # OrderEndpoint.cs belongs in Api/
ddd.layers.presentation.extra_subfolders = GraphQL

ddd.layers.application.extra_kinds = Command, Query, Handler
ddd.layers.application.extra_subfolders = Commands, Queries, Handlers

ddd.layers.infrastructure.subfolders = Persistence, Messaging, Http   # restrict Infrastructure/ (default: any)
```

Re-run `dotnet build` after each change until the remaining warnings are real ones.

## 4. Adopt the rules in order

Turning everything on at once in a large codebase gives a wall of warnings. This order fixes the cheapest,
highest-value problems first. Switch rules off with `none` and remove the lines as you go:

| Step | Codes                        | What you fix                                                                 |
| ---- | ---------------------------- | ---------------------------------------------------------------------------- |
| 1    | `DDD001`, `DDD002`           | Files in the wrong layer or folder. Moves only, no code changes.             |
| 2    | `DDD008`                     | Global usings inside layers. Add local `using` directives instead.           |
| 3    | `DDD004`                     | Frameworks in the domain. Introduce ports for I/O (clock, ids, persistence). |
| 4    | `DDD003`                     | Outward dependencies between layers.                                         |
| 5    | `DDD007`, `DDD005`, `DDD006` | Ports as interfaces; implementations implement them; callers use ports.      |

```ini
# .globalconfig, step 1: only the structure rules
dotnet_diagnostic.DDD003.severity = none
dotnet_diagnostic.DDD004.severity = none
dotnet_diagnostic.DDD005.severity = none
dotnet_diagnostic.DDD006.severity = none
dotnet_diagnostic.DDD007.severity = none
dotnet_diagnostic.DDD008.severity = none
```

For problems you cannot fix yet, suppress them where they are and fix them later:

```csharp
#pragma warning disable DDD004 // moving the EF Core mapping to Infrastructure, ISSUE-123
using Microsoft.EntityFrameworkCore;
#pragma warning restore DDD004
```

## 5. Ports in C#

The rules expect the ports-and-adapters shape the [example service](../../examples/csharp/ordering-service) uses:

```csharp
// Domain/Interfaces/IClock.cs: the port, types only (DDD007)
public interface IClock
{
    string Now();
}

// Infrastructure/Runtime/SystemClockAdapter.cs: implements the port (DDD005)
public sealed class SystemClockAdapter(TimeProvider time) : IClock
{
    public string Now() => time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);
}

// Application/Services/OrderService.cs: depends on the port only (DDD006)
public sealed class OrderService(IOrderRepository orders, IClock clock) : IOrderService { ... }

// Bootstrap/CompositionRoot.cs: outside the layers, the only place that knows both
IOrderService orders = new OrderService(new InMemoryOrderRepository(), new SystemClockAdapter(TimeProvider.System));
```

With `Microsoft.Extensions.DependencyInjection`, the composition root is your `Program.cs` or an
`AddOrdering(this IServiceCollection services)` extension outside the layers:
`services.AddSingleton<IClock, SystemClockAdapter>()`.

## 6. Allow what your domain really needs

The domain may use a short list of pure namespaces (`System`, the generic collections, LINQ, `System.Text`,
`System.Threading.Tasks` and `CancellationToken` for async ports ...), minus ambient I/O such as `Console` and
`Environment`. If you deliberately use a pure library in the domain, allow it by name:

```ini
ddd.rules.no-framework-in-domain.allow = NodaTime, Acme.Primitives.*
```

Your own shared-kernel projects count as first-party when their namespace starts with the first segment of the
assembly name (`Ordering.SharedKernel` for `Ordering.Domain`). Add other roots with `ddd.first_party`.

Every rule's options are listed on its [doc page](rules).

## 7. Run it everywhere

**Fail the build** on DDD problems, in the `.globalconfig`:

```ini
dotnet_diagnostic.DDD001.severity = error
# ... one line per code, or <TreatWarningsAsErrors>true</TreatWarningsAsErrors> for every warning
```

**GitHub Actions**: nothing extra. `dotnet build` runs the analyzers:

```yaml
- uses: actions/setup-dotnet@<pinned sha>
  with:
    dotnet-version: 10.0.x
- run: dotnet build --warnaserror
```

**Editors**: Visual Studio, Rider and VS Code with C# Dev Kit run the analyzers as you type once the package is
restored. Live analysis covers open files; full-solution analysis is a setting in each editor.

## Troubleshooting

| Symptom                                                        | Cause and fix                                                                                                                                                        |
| -------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Nothing is ever reported                                       | The layer folders have other names, or sit above the project's parent folder. Set `ddd.layers.<name>.folder` or `ddd.root`.                                          |
| `DDD004` on your own shared project                            | Its namespace does not start with your assembly's first segment. Add it to `ddd.first_party`.                                                                        |
| `DDD000 ddd.... is not a known setting`                        | A key in `.globalconfig` is misspelt or has a value of the wrong type; the message says which.                                                                       |
| Settings in `.editorconfig` have no effect                     | The analyzers read global options only. Put `ddd.*` keys in a `.globalconfig` (with `is_global = true`).                                                             |
| A cross-project dependency is not reported                     | The other project's namespaces do not follow its folders, so the type cannot be placed in a layer. See the [design doc](../architecture/csharp-analyzers.md#limits). |
| Warnings in the IDE but not in `dotnet build` (or the reverse) | The package was added to some projects only. Add it in `Directory.Build.props`.                                                                                      |
