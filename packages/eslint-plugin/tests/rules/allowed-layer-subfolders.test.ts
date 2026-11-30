import { allowedLayerSubfolders } from "../../src/rules/allowed-layer-subfolders.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();
const code = "export const x = 1;";

ruleTester.run("allowed-layer-subfolders", allowedLayerSubfolders, {
  valid: [
    { code, filename: "src/domain/contracts/user.contract.ts" },
    { code, filename: "src/domain/user.entity.ts" },
    { code, filename: "src/application/use-cases/rename-order.ts" },
    { code, filename: "src/infrastructure/persistence/postgres/postgresUser.repository.ts" },
    { code, filename: "src/presentation/controllers/user.controller.ts" },
    {
      code,
      filename: "src/domain/utils/slug.ts",
      settings: { ddd: { layers: { domain: { extraSubfolders: ["utils"] } } } },
    },
    {
      code,
      filename: "src/presentation/anything/x.ts",
      settings: { ddd: { layers: { presentation: { subfolders: "any" } } } },
    },
  ],
  invalid: [
    {
      code,
      filename: "src/domain/utils/slug.ts",
      errors: [
        {
          messageId: "notAllowed",
          data: {
            layer: "domain",
            folder: "utils",
            allowed: "contracts, interfaces, errors, model, events, constants",
          },
        },
      ],
    },
    {
      code,
      filename: "src/application/controllers/user.controller.ts",
      errors: [{ messageId: "notAllowed" }],
    },
  ],
});
