# Examples

| Folder                                                        | What                                                                                                                             |
| ------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------- |
| [`ordering-service/`](ordering-service)                       | A small DDD service (HTTP API for orders) that passes every rule of `flake8-domain-driven-design`. Use it as a reference layout. |
| [`ordering-service-violations/`](ordering-service-violations) | One file per rule that breaks it on purpose. Each file starts with `# expect: DDD00N`.                                           |

Both are test fixtures: `packages/python-plugin/tests/test_examples.py` lints the service and expects zero
problems, and lints each violation file and expects exactly the codes named in its `expect` comment.

## The ordering service

The same service as the [TypeScript example](../typescript), in idiomatic Python with no third-party
dependencies. Ports are `typing.Protocol` classes; implementations subclass them.

```
src/ordering/
  domain/
    contracts/order_contract.py                  frozen dataclasses and a StrEnum
    errors/domain_error.py                       domain errors with stable codes
    interfaces/                                  ports: OrderRepository, Clock, IdGenerator
    model/order_entity.py                        the Order aggregate
    model/money_value_object.py                  a value object
  application/
    interfaces/                                  use-case ports: OrderService, OrderNotifier
    services/order_service.py                    DefaultOrderService(OrderService)
    policies/order_size_policy.py                a business rule
  infrastructure/
    persistence/in_memory/in_memory_order_repository.py
    system/system_clock_adapter.py, uuid_id_generator_adapter.py
    notifications/console_order_notifier_adapter.py
    config/environment_config.py
  presentation/
    controllers/order_controller.py              depends on the OrderService port only
    endpoints/order_router.py                    route table
    middlewares/error_handler_middleware.py      domain errors -> HTTP status
    schemas/place_order_schema.py                request validation
    http_server_builder.py                       http.server
  bootstrap/composition_root.py                  the only place that knows concrete classes
  __main__.py
```

Run it with Python 3.11+:

```sh
cd examples/python/ordering-service
PYTHONPATH=src python -m ordering
curl -X POST localhost:3000/orders -d '{"customerId":"c1","lines":[{"sku":"A","quantity":2,"unitPriceCents":500}]}'
```

Lint it: `ddd-lint examples/python/ordering-service` (or `flake8 --select DDD` from that folder).
