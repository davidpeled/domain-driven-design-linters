# Examples

| Folder                                                        | What                                                                                                                                    |
| ------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------- |
| [`ordering-service/`](ordering-service)                       | A small DDD service (HTTP API for orders) that passes every rule of `eslint-plugin-domain-driven-design`. Use it as a reference layout. |
| [`ordering-service-violations/`](ordering-service-violations) | One file per rule that breaks it on purpose. Each file starts with `// expect: ddd/<rule>`.                                             |

Both are test fixtures: `packages/eslint-plugin/tests/examples.test.ts` lints the service and expects zero
problems, and lints each violation file and expects exactly the rules named in its `expect` comment.
`npm run typecheck` also type-checks the service.

## The ordering service

```
src/
  domain/
    contracts/order.contract.ts             data shapes and `as const` enums
    errors/domain.error.ts                  domain errors with stable codes
    interfaces/                             ports: IOrderRepository, IClock, IIdGenerator
    model/order.entity.ts                   the Order aggregate
    model/money.valueObject.ts              a value object
  application/
    interfaces/                             use-case ports: IOrderService, IOrderNotifier
    services/order.service.ts               OrderService implements IOrderService
    policies/orderSize.policy.ts            a business rule
  infrastructure/
    persistence/inMemory/inMemoryOrder.repository.ts
    system/systemClock.adapter.ts, uuidIdGenerator.adapter.ts
    notifications/consoleOrderNotifier.adapter.ts
    config/environment.config.ts
  presentation/
    controllers/order.controller.ts         depends on IOrderService only
    endpoints/order.router.ts               route table
    middlewares/errorHandler.middleware.ts  domain errors -> HTTP status
    schemas/placeOrder.schema.ts            request validation
    httpServer.builder.ts                   node:http server
  bootstrap/composition.root.ts             the only place that knows concrete classes
  main.ts
```

Run it with Node 22.18+ (type stripping): `node examples/typescript/ordering-service/src/main.ts`, then
`curl -X POST localhost:3000/orders -d '{"customerId":"c1","lines":[{"sku":"A","quantity":2,"unitPriceCents":500}]}'`.
