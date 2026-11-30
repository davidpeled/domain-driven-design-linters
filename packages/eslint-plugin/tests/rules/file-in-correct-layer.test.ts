import { fileInCorrectLayer } from "../../src/rules/file-in-correct-layer.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();
const code = "export const x = 1;";

ruleTester.run("file-in-correct-layer", fileInCorrectLayer, {
  valid: [
    { code, filename: "src/presentation/controllers/user.controller.ts" },
    { code, filename: "src/domain/interfaces/userRepository.interface.ts" },
    { code, filename: "src/application/interfaces/userManagementService.interface.ts" },
    { code, filename: "src/infrastructure/persistence/postgres/postgresUser.repository.ts" },
    // Kinds owned by more than one layer.
    { code, filename: "src/application/strategies/basicAuthentication.strategy.ts" },
    { code, filename: "src/infrastructure/access/openAccess.strategy.ts" },
    { code, filename: "src/domain/constants.ts" },
    // Casing of the kind does not matter.
    { code, filename: "src/infrastructure/postgres-database.health-check.ts" },
    // Unknown kinds, files without a kind, files outside layers and tests are ignored.
    { code, filename: "src/domain/model/trip-discovery.ts" },
    { code, filename: "src/domain/thing.unknownKind.ts" },
    { code, filename: "src/bootstrap/composition.root.ts" },
    { code, filename: "tests/users.controller.ts" },
    { code, filename: "src/application/user.controller.spec.ts" },
    // Custom layer folder and kinds.
    {
      code,
      filename: "src/api/user.controller.ts",
      settings: { ddd: { layers: { presentation: { folder: "api" } } } },
    },
    {
      code,
      filename: "src/application/controllers/user.controller.ts",
      settings: { ddd: { layers: { application: { extraKinds: ["controller"] } } } },
    },
  ],
  invalid: [
    {
      code,
      filename: "src/application/controllers/user.controller.ts",
      errors: [
        {
          messageId: "wrongLayer",
          data: {
            fileName: "user.controller.ts",
            kind: "controller",
            expected: "presentation/",
            actual: "application",
          },
        },
      ],
    },
    {
      code,
      filename: "src/domain/postgresUser.repository.ts",
      errors: [{ messageId: "wrongLayer" }],
    },
    {
      code,
      filename: "src/presentation/authentication.service.ts",
      errors: [{ messageId: "wrongLayer" }],
    },
    {
      code,
      filename: "src/domain/access.strategy.ts",
      errors: [
        {
          messageId: "wrongLayer",
          data: {
            fileName: "access.strategy.ts",
            kind: "strategy",
            expected: "application/ or infrastructure/",
            actual: "domain",
          },
        },
      ],
    },
    {
      code,
      filename: "/repo/services/users/src/infrastructure/obsidian/trips.view.ts",
      errors: [{ messageId: "wrongLayer" }],
    },
    {
      code,
      filename: "lib/core/user.controller.ts",
      settings: { ddd: { root: "lib", layers: { application: { folder: "core" } } } },
      errors: [{ messageId: "wrongLayer" }],
    },
  ],
});
