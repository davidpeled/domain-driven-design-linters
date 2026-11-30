# ddd/layer-imports

Enforce the dependency direction between layers: dependencies point inward, toward the domain.

## Rule details

Every import, re-export and dynamic `import()` of a file inside a layer is checked against what the
importing file's layer may depend on:

| Layer          | May import                                       |
| -------------- | ------------------------------------------------ |
| domain         | domain                                           |
| application    | application, domain                              |
| infrastructure | infrastructure, domain, `application/interfaces` |
| presentation   | presentation, application, domain                |

Infrastructure may reach into application only for its ports (`application/interfaces`), never its use
cases. Files outside the layers (`bootstrap/`, `main.ts`, tests) are not checked, so the composition root can
wire everything. Imports of packages are left to [`no-framework-in-domain`](no-framework-in-domain.md).

Relative imports, directory imports (`../domain/interfaces`) and the aliases in `settings.ddd.aliases`
are resolved. Other path aliases are treated as packages and ignored.

Examples of **incorrect** code:

```ts
// src/domain/model/order.entity.ts
import { OrderService } from "../../application/services/order.service.js";

// src/application/services/order.service.ts
import { PostgresOrderRepository } from "../../infrastructure/persistence/postgresOrder.repository.js";

// src/presentation/controllers/order.controller.ts
import type { Row } from "../../infrastructure/row.mapper.js";
```

Examples of **correct** code:

```ts
// src/application/services/order.service.ts
import type { IOrderRepository } from "../../domain/interfaces/orderRepository.interface.js";

// src/infrastructure/persistence/postgres/postgresOrder.repository.ts
import type { INotifier } from "../../../application/interfaces/notifier.interface.js";
```

## Options

```js
"ddd/layer-imports": ["error", {
  // Per layer: layer names, or `layer/folder` for one sub-folder. Replaces the defaults for the layers given.
  allow: { infrastructure: ["infrastructure", "application", "domain"] },
  ignoreTypeImports: false, // true skips `import type` / `export type`
}]
```

Path aliases go in the shared settings:

```js
settings: { ddd: { aliases: { "@/": "src/" } } }
```
