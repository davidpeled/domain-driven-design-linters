# DDD003 layer-imports

Enforce the dependency direction between layers: dependencies point inward, toward the domain.

ESLint counterpart: [`ddd/layer-imports`](../../eslint-plugin/rules/layer-imports.md). Python counterpart:
[DDD003](../../python-plugin/rules/layer-imports.md).

## Rule details

| Layer          | May depend on                                                |
| -------------- | ------------------------------------------------------------ |
| domain         | domain                                                       |
| application    | application, domain                                          |
| infrastructure | infrastructure, domain, `Application/Interfaces` (its ports) |
| presentation   | presentation, application, domain                            |

A file's dependencies are its `using` directives (namespace, `using static` and aliases) and every type it names,
however it reaches it: a `using` in the same file, a fully qualified name, a `global using` elsewhere or an
extension method. A type declared in the project is classified by its file; a type from another project, and a
namespace in a `using`, by its namespace (`Ordering.Infrastructure.Persistence` is `Infrastructure/Persistence/`).
When a `using` directive is reported, the types used through it are not reported again. Code outside the layers
(`Bootstrap/`, `Program.cs`) is not checked; it is where the layers are wired together.

Examples of **incorrect** code:

```csharp
// Domain/Model/OrderEntity.cs
using Ordering.Infrastructure.Persistence;

// Presentation/Controllers/HealthController.cs
var port = Ordering.Infrastructure.Config.EnvironmentConfig.Read(env).Port;

// Infrastructure/Notifications/EmailAdapter.cs
using Ordering.Application.Services;
```

Examples of **correct** code:

```csharp
// Application/Services/OrderService.cs
using Ordering.Domain.Interfaces;

// Infrastructure/Notifications/EmailAdapter.cs
using Ordering.Application.Interfaces;
```

## Options

```ini
# Replaces the defaults for the layers given.
ddd.rules.layer-imports.allow.domain = domain, application/interfaces
```

An `allow` entry is a layer name, or `layer/folder` to allow only one sub-folder of that layer. Layers missing
from the map are not checked. Python's `ignore_type_checking_imports` has no counterpart: C# has no type-only
imports.
