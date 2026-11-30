import { noLayerBarrels } from "../../src/rules/no-layer-barrels.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();
const code = 'export * from "./user.contract.js";';

ruleTester.run("no-layer-barrels", noLayerBarrels, {
  valid: [
    { code, filename: "src/index.ts" },
    { code, filename: "src/domain/contracts/user.contract.ts" },
    { code, filename: "packages/lib/index.ts" },
  ],
  invalid: [
    {
      code,
      filename: "src/domain/index.ts",
      errors: [{ messageId: "barrel", data: { layer: "domain", path: "index.ts" } }],
    },
    {
      code,
      filename: "src/application/services/index.js",
      errors: [{ messageId: "barrel", data: { layer: "application", path: "services/index.js" } }],
    },
  ],
});
