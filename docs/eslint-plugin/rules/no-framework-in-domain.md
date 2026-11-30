# ddd/no-framework-in-domain

Keep the domain framework-free: no third-party packages or Node built-ins except an explicit allow-list.

## Rule details

The domain models the business. It should not know about HTTP, databases, ORMs, HTTP clients or the
runtime. Every import of a package (anything that is not relative or a configured alias) from a file in
`domain/` is reported, including Node built-ins such as `node:crypto`. A package that is a pure library
(for example a shared kernel or a validation library you have chosen to use in the domain) can be
allowed explicitly.

This is an allow-list rather than a deny-list of known frameworks, so a new framework cannot slip in
under a name nobody thought to list.

Examples of **incorrect** code:

```ts
// src/domain/model/order.entity.ts
import express from "express";
import { Entity } from "typeorm";
import { randomUUID } from "node:crypto";
import type { AxiosInstance } from "axios";
```

Examples of **correct** code:

```ts
// src/domain/model/order.entity.ts
import { Money } from "./money.valueObject.js";
import type { IIdGenerator } from "../interfaces/idGenerator.interface.js";
```

## Options

```js
"ddd/no-framework-in-domain": ["error", {
  layers: ["domain"],          // add "application" to keep use cases framework-free too
  allow: ["zod", "@acme/*"],   // exact package names; "@scope/*" allows a whole scope
  allowNodeBuiltins: false,    // true allows node:* imports
  allowTypeImports: false,     // true allows `import type` from any package
}]
```
