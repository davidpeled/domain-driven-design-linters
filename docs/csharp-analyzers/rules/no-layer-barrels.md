# DDD008 no-layer-barrels

Disallow `global using` directives in files inside a layer.

ESLint counterpart: [`ddd/no-layer-barrels`](../../eslint-plugin/rules/no-layer-barrels.md). Python counterpart:
[DDD008](../../python-plugin/rules/no-layer-barrels.md).

## Rule details

C# has no barrel files, but a `global using` does the same job: it makes a namespace visible in every file of the
project, so nobody can see from a file which layer a type comes from, and an outward dependency looks like a local
one. Each `global using` directive (namespace, `static` or alias) in a file inside a layer is reported. Import
namespaces with a `using` in the files that need them.

A `GlobalUsings.cs` at the project root, outside the layers, is not checked, and neither are the implicit usings
the SDK generates in `obj/`. Even through a global using, every type a file names is still checked by
[DDD003](layer-imports.md) and [DDD004](no-framework-in-domain.md).

Examples of **incorrect** code:

```csharp
// Domain/GlobalUsings.cs
global using Ordering.Domain.Interfaces;
global using Ordering.Domain.Model;
```

Examples of **correct** code:

```csharp
// GlobalUsings.cs (project root, outside the layers)
global using System;

// Application/Services/OrderService.cs
using Ordering.Domain.Interfaces;
```

## Options

None.
