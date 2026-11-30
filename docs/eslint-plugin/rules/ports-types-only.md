# ddd/ports-types-only

Require port files to hold types only.

## Rule details

Ports are the interfaces that adapters implement. A port file is any file in an `interfaces/`
folder inside a layer, or any `*.interface.ts` file inside a layer. It may contain imports,
`interface` and `type` declarations, `declare` statements and re-exports. Anything that exists at
runtime (classes, functions, variables, enums, default exports of values) is reported.

Type guards (`function isX(value): value is X`) are allowed by default, because they only refine
a port's type.

Contract files (`*.contract.ts`) are not ports and may hold `as const` objects and helpers.

Examples of **incorrect** code:

```ts
// src/domain/interfaces/userRepository.interface.ts
export const DEFAULT_LIMIT = 10;
export class UserRepository {}
export enum Channel {
  Email,
}
```

Examples of **correct** code:

```ts
// src/domain/interfaces/userRepository.interface.ts
import type { User } from "../contracts/user.contract.js";

export interface IUserRepository {
  findById(id: string): Promise<User | null>;
}
```

## Options

```js
"ddd/ports-types-only": ["error", {
  allowTypeGuards: true,         // allow `value is T` functions
  portFolders: ["interfaces"],   // folders whose files are ports
  portKinds: ["interface"],      // file kinds that are ports anywhere in a layer
}]
```
