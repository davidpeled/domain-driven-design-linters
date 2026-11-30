import { layerImports } from "../../src/rules/layer-imports.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();

ruleTester.run("layer-imports", layerImports, {
  valid: [
    {
      filename: "src/domain/model/order.entity.ts",
      code: 'import type { OrderId } from "../contracts/order.contract.js";\nimport { DomainError } from "../errors/domain.error.js";',
    },
    {
      filename: "src/application/services/order.service.ts",
      code: 'import type { IOrderRepository } from "../../domain/interfaces/orderRepository.interface.js";\nimport type { IOrderService } from "../interfaces/orderService.interface.js";',
    },
    {
      filename: "src/infrastructure/persistence/postgres/postgresOrder.repository.ts",
      code: 'import type { IOrderRepository } from "../../../domain/interfaces/orderRepository.interface.js";\nimport type { INotifier } from "../../../application/interfaces/notifier.interface.js";\nimport pg from "pg";',
    },
    {
      filename: "src/presentation/controllers/order.controller.ts",
      code: 'import type { IOrderService } from "../../application/interfaces/orderService.interface.js";\nimport express from "express";',
    },
    // Directory imports and re-exports resolve too.
    { filename: "src/application/x.service.ts", code: 'export * from "../domain/interfaces";' },
    // Files outside the layers (composition root, tests) are not checked, and imports outside the layers are ignored.
    {
      filename: "src/bootstrap/composition.root.ts",
      code: 'import { PgRepo } from "../infrastructure/pg.repository.js";',
    },
    { filename: "src/domain/order.entity.ts", code: 'import { clock } from "../shared/clock.js";' },
    // Type imports can be skipped.
    {
      filename: "src/presentation/user.controller.ts",
      code: 'import type { Row } from "../infrastructure/row.mapper.js";',
      options: [{ ignoreTypeImports: true }],
    },
    // Custom allow-lists.
    {
      filename: "src/infrastructure/obsidian/trips.view.ts",
      code: 'import type { TripsController } from "../../application/controllers/trips.controller.js";',
      options: [{ allow: { infrastructure: ["infrastructure", "application", "domain"] } }],
    },
    // Aliases resolve like relative imports.
    {
      filename: "src/application/order.service.ts",
      code: 'import type { Order } from "@/domain/contracts/order.contract.js";',
      settings: { ddd: { aliases: { "@/": "src/" } } },
    },
  ],
  invalid: [
    {
      filename: "src/domain/model/order.entity.ts",
      code: 'import { OrderService } from "../../application/services/order.service.js";',
      errors: [
        {
          messageId: "outward",
          data: {
            from: "domain",
            to: "application/services",
            source: "../../application/services/order.service.js",
            allowed: "domain",
          },
        },
      ],
    },
    {
      filename: "src/application/services/order.service.ts",
      code: 'import { PostgresOrderRepository } from "../../infrastructure/persistence/postgresOrder.repository.js";\nimport { OrderController } from "../../presentation/controllers/order.controller.js";',
      errors: [
        { messageId: "outward", line: 1 },
        { messageId: "outward", line: 2 },
      ],
    },
    {
      filename: "src/infrastructure/pg.repository.ts",
      code: 'import { OrderService } from "../application/services/order.service.js";',
      errors: [{ messageId: "outward" }],
    },
    {
      filename: "src/presentation/controllers/order.controller.ts",
      code: 'import type { Row } from "../../infrastructure/row.mapper.js";\nconst lazy = () => import("../../infrastructure/pg.adapter.js");\nexport { x } from "../../infrastructure/x.adapter.js";',
      errors: [{ messageId: "outward" }, { messageId: "outward" }, { messageId: "outward" }],
    },
    {
      filename: "src/domain/order.entity.ts",
      code: 'import { db } from "@/infrastructure/db.adapter.js";',
      settings: { ddd: { aliases: { "@/": "src/" } } },
      errors: [{ messageId: "outward" }],
    },
  ],
});
