# ddd/service-implements-port

Require service, repository, adapter, gateway, resolver and strategy classes to implement a port.

## Rule details

Ports and adapters: callers and the DI container should depend on an interface (the port), never
on a concrete class. Every non-abstract class in a file of a checked kind must have an
`implements` clause, and at least one implemented interface must be imported from a port module:
a file in an `interfaces/` folder or a `*.interface.ts` file.

The interface name does not have to match the class: one port can have several implementations.

An interface declared in the same file as the class does not count, because nothing else can
depend on it without importing the class's module.

Examples of **incorrect** code:

```ts
// src/application/services/authentication.service.ts
export class AuthenticationService {}
```

```ts
// src/application/services/auditQuery.service.ts
interface IAuditQueryService {
  list(): void;
}
export class AuditQueryService implements IAuditQueryService {}
```

Examples of **correct** code:

```ts
// src/application/services/userManagement.service.ts
import type { IUserManagementService } from "../interfaces/userManagementService.interface.js";

export class UserManagementService implements IUserManagementService {}
```

```ts
// src/infrastructure/in-memory/inMemoryQuery.repository.ts
import type { IQueryRepository } from "../../domain/interfaces/queryRepository.interface.js";

export class InMemoryQueryRepository implements IQueryRepository {}
```

Abstract classes and files outside the layer folders are not checked.

## Options

```js
"ddd/service-implements-port": ["error", {
  // File kinds whose classes must implement a port.
  kinds: ["service", "repository", "adapter", "gateway", "resolver", "strategy"],
  // Regular expressions; an import whose source matches one counts as a port.
  portSources: ["(^|/)interfaces(/|$)", "\\.interface(\\.[cm]?[jt]s)?$"],
}]
```
