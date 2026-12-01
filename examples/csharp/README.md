# Examples

| Folder                                                        | What                                                                                                                              |
| ------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------- |
| [`ordering-service/`](ordering-service)                       | A small DDD service (HTTP API for orders) that passes every rule of `DomainDrivenDesign.Analyzers`. Use it as a reference layout. |
| [`ordering-service-violations/`](ordering-service-violations) | One file per rule that breaks it on purpose, each starting with `// expect: DDD00N`, plus the clean files they need to compile.   |

Both are test fixtures: `packages/csharp-analyzers/tests/DomainDrivenDesign.Analyzers.Tests/ExamplesTests.cs`
analyzes the service and expects zero problems, and analyzes the violations project and expects exactly the codes
named in each file's `expect` comment and nothing from the other files. CI also builds the service with the
analyzer attached and every DDD rule set to error (its `.globalconfig`).

## The ordering service

The same service as the [TypeScript](../typescript) and [Python](../python) examples, as an ASP.NET Core minimal
API with no NuGet packages. Ports are interfaces with the `I` prefix; implementations take the role name.

```
Domain/
  Contracts/OrderContract.cs                    records and an enum
  Errors/DomainException.cs                     domain exceptions with stable codes
  Interfaces/                                   ports: IOrderRepository, IClock, IIdGenerator
  Model/OrderEntity.cs                          the Order aggregate
  Model/MoneyValueObject.cs                     a value object
Application/
  Interfaces/                                   use-case ports: IOrderService, IOrderNotifier
  Services/OrderService.cs                      OrderService : IOrderService
  Policies/OrderSizePolicy.cs                   a business rule
Infrastructure/
  Persistence/InMemory/InMemoryOrderRepository.cs
  Runtime/SystemClockAdapter.cs, GuidIdGeneratorAdapter.cs
  Notifications/LoggingOrderNotifierAdapter.cs
  Config/EnvironmentConfig.cs
Presentation/
  Controllers/OrderController.cs                depends on the IOrderService port only
  Endpoints/OrderRouter.cs                      route table (minimal API)
  Middlewares/ErrorHandlerMiddleware.cs         domain exceptions -> HTTP status
  Schemas/PlaceOrderSchema.cs                   request validation
  HttpServerBuilder.cs                          WebApplication and JSON options
Bootstrap/CompositionRoot.cs                    the only place that knows concrete classes
Program.cs
```

`Infrastructure/Runtime/` stands in for the other examples' `system/` folder: a folder named `System` would create
an `Ordering.Infrastructure.System` namespace that hides `System` inside the project.

Run it with the .NET 10 SDK:

```sh
cd examples/csharp/ordering-service
dotnet run
curl -X POST localhost:3000/orders -H 'content-type: application/json' \
  -d '{"customerId":"c1","lines":[{"sku":"A","quantity":2,"unitPriceCents":500}]}'
```

`dotnet build` analyzes it; the project references the analyzer from source and imports the package's
`build/` props by hand, as a `PackageReference` would.
