import { dependOnPorts } from "../../src/rules/depend-on-ports.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();

ruleTester.run("depend-on-ports", dependOnPorts, {
  valid: [
    {
      filename: "src/application/services/order.service.ts",
      code: [
        'import type { IOrderRepository } from "../../domain/interfaces/orderRepository.interface.js";',
        'import type { Order } from "../../domain/contracts/order.contract.js";',
        'import { OrderNotFoundError } from "../../domain/errors/domain.error.js";',
        'import { toResponse } from "../mappers/order.mapper.js";',
      ].join("\n"),
    },
    {
      filename: "src/presentation/controllers/order.controller.ts",
      code: 'import type { IOrderService } from "../../application/interfaces/orderService.interface.js";',
    },
    // The composition root and infrastructure may import implementations.
    {
      filename: "src/bootstrap/composition.root.ts",
      code: 'import { OrderService } from "../application/services/order.service.js";',
    },
    {
      filename: "src/infrastructure/factories/strategy.factory.ts",
      code: 'import { OpenAccessStrategy } from "../access/openAccess.strategy.js";',
    },
    // Custom kinds.
    {
      filename: "src/application/order.service.ts",
      code: 'import { Other } from "./other.service.js";',
      options: [{ kinds: ["repository"] }],
    },
  ],
  invalid: [
    {
      filename: "src/application/services/authentication.service.ts",
      code: 'import { TokenSessionService } from "./tokenSession.service.js";',
      errors: [
        { messageId: "concrete", data: { kind: "service", source: "./tokenSession.service.js" } },
      ],
    },
    {
      filename: "src/presentation/controllers/user.controller.ts",
      code: 'import type { UserManagementService } from "../../application/services/userManagement.service.js";',
      errors: [
        {
          messageId: "concrete",
          data: { kind: "service", source: "../../application/services/userManagement.service.js" },
        },
      ],
    },
    {
      filename: "src/application/services/order.service.ts",
      code: 'import { PostgresOrderRepository } from "../../infrastructure/postgresOrder.repository.js";\nimport { BasicStrategy } from "../strategies/basic.strategy.js";',
      errors: [
        {
          messageId: "concrete",
          data: { kind: "repository", source: "../../infrastructure/postgresOrder.repository.js" },
        },
        {
          messageId: "concrete",
          data: { kind: "strategy", source: "../strategies/basic.strategy.js" },
        },
      ],
    },
  ],
});
