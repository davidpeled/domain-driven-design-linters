# ddd/depend-on-ports

Require application and presentation code to import ports (interfaces), not concrete services,
repositories or adapters.

## Rule details

With ports and adapters, a use case depends on `IOrderRepository`, never on `PostgresOrderRepository`,
and a controller depends on `IOrderService`, never on `OrderService`. The composition root is the only
place that knows the concrete classes and injects them.

In `application/` and `presentation/`, importing a file whose kind is `service`, `repository`,
`adapter`, `gateway`, `resolver` or `strategy` is reported, wherever that file lives. Ports
(`interfaces/`, `*.interface.ts`), contracts, errors, mappers and other kinds are fine. Type-only imports
of a concrete class are reported too, because the code still depends on that class's shape.

This complements [`service-implements-port`](service-implements-port.md): that rule makes every
implementation have a port, this one makes callers use it.

Examples of **incorrect** code:

```ts
// src/application/services/authentication.service.ts
import { TokenSessionService } from "./tokenSession.service.js";

// src/presentation/controllers/user.controller.ts
import type { UserManagementService } from "../../application/services/userManagement.service.js";
```

Examples of **correct** code:

```ts
// src/application/services/authentication.service.ts
import type { ITokenSessionService } from "../interfaces/tokenSessionService.interface.js";

// src/presentation/controllers/user.controller.ts
import type { IUserManagementService } from "../../application/interfaces/userManagementService.interface.js";
```

## Options

```js
"ddd/depend-on-ports": ["error", {
  layers: ["application", "presentation"],
  kinds: ["service", "repository", "adapter", "gateway", "resolver", "strategy"],
}]
```
