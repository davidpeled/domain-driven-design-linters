# DDD004 no-framework-in-domain

Keep the domain framework-free: no packages or I/O namespaces, except an explicit allow-list.

ESLint counterpart: [`ddd/no-framework-in-domain`](../../eslint-plugin/rules/no-framework-in-domain.md). Python
counterpart: [DDD004](../../python-plugin/rules/no-framework-in-domain.md).

## Rule details

The domain models the business. It should not know about HTTP, databases, ORMs, serializers, the file system or
the environment. Every dependency of a file in `Domain/` on a namespace or type that is not first-party is
reported unless it is allowed. First-party code (declared in the project, or in a namespace listed in
`ddd.first_party`) is not checked here (see [DDD003](layer-imports.md)).

This is an allow-list, so a new framework cannot slip in under a name nobody thought to list. A C# domain cannot
be written without `System` and the generic collections, so these pure namespaces are allowed by default:

`System`, `System.Collections.Generic`, `System.Collections.Immutable`, `System.Collections.ObjectModel`,
`System.Collections.Frozen`, `System.Linq`, `System.Text`, `System.Text.RegularExpressions`,
`System.Globalization`, `System.Numerics`, `System.Diagnostics.CodeAnalysis`, `System.Threading.Tasks`,
`System.Threading.CancellationToken`

An entry allows the types of that namespace, not its sub-namespaces; `Name.*` allows the namespace and every
namespace below it; a full type name allows that type (and a `using` of its namespace). Some types in `System` are
ambient I/O, so a **deny** list takes them back out: `System.Console`, `System.Environment`, `System.AppContext`,
`System.AppDomain`, `System.GC`, `System.Random`.

Examples of **incorrect** code:

```csharp
// Domain/Model/OrderEntity.cs
using System.IO;
using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

Console.WriteLine("order placed");
```

Examples of **correct** code:

```csharp
// Domain/Model/OrderEntity.cs
using System;
using System.Collections.Generic;
using System.Linq;
using Ordering.Domain.Errors;
```

## Options

```ini
ddd.rules.no-framework-in-domain.layers = domain              # add application to keep use cases framework-free too
ddd.rules.no-framework-in-domain.allow = NodaTime, Acme.Primitives.*
ddd.rules.no-framework-in-domain.allow_stdlib = System.Text.Json   # added to the default list
ddd.rules.no-framework-in-domain.stdlib = System, System.Linq      # replaces the default list
ddd.rules.no-framework-in-domain.deny = System.Console, System.Random
```
