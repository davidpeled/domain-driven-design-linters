import { serviceImplementsPort } from "../../src/rules/service-implements-port.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();

ruleTester.run("service-implements-port", serviceImplementsPort, {
  valid: [
    {
      filename: "src/application/services/userManagement.service.ts",
      code: `
        import type { IUserManagementService } from "../interfaces/userManagementService.interface.js";
        export class UserManagementService implements IUserManagementService {}
      `,
    },
    // Names need not match: one port, many implementations.
    {
      filename: "src/infrastructure/in-memory/inMemoryQuery.repository.ts",
      code: `
        import type { IQueryRepository } from "../../domain/interfaces/queryRepository.interface.js";
        export class InMemoryQueryRepository implements IQueryRepository {}
      `,
    },
    // Generic ports, namespace imports and extra (non-port) interfaces.
    {
      filename: "src/application/strategies/basicAuthentication.strategy.ts",
      code: `
        import type { IAuthenticationStrategy } from "../../domain/interfaces/authenticationStrategy.interface.js";
        import type { Disposable } from "./disposable.js";
        export class BasicAuthenticationStrategy implements Disposable, IAuthenticationStrategy<string> {}
      `,
    },
    {
      filename: "src/infrastructure/obsidian/obsidian-workspace.gateway.ts",
      code: `
        import type * as ports from "../../domain/interfaces/ports";
        export class ObsidianWorkspaceGateway implements ports.WorkspaceGateway {}
      `,
    },
    // Abstract base classes, other kinds, and files outside layers are not checked.
    {
      filename: "src/application/services/base.service.ts",
      code: "export abstract class BaseService {}",
    },
    {
      filename: "src/presentation/controllers/user.controller.ts",
      code: "export class UserController {}",
    },
    {
      filename: "src/infrastructure/postgresPool.factory.ts",
      code: "export class PostgresPoolFactory {}",
    },
    { filename: "tests/fakes/inMemory.repository.ts", code: "export class InMemoryRepository {}" },
    // Custom port sources (e.g. a shared ports package).
    {
      filename: "src/application/services/billing.service.ts",
      code: 'import type { IBilling } from "@acme/ports";\nexport class BillingService implements IBilling {}',
      options: [{ portSources: ["^@acme/ports$"] }],
    },
  ],
  invalid: [
    {
      filename: "src/application/services/authentication.service.ts",
      code: "export class AuthenticationService {}",
      errors: [{ messageId: "missingPort", data: { name: "AuthenticationService" } }],
    },
    {
      filename: "src/application/services/auditQuery.service.ts",
      code: `
        interface IAuditQueryService { list(): void }
        export class AuditQueryService implements IAuditQueryService { list() {} }
      `,
      errors: [
        {
          messageId: "notAPort",
          data: { name: "AuditQueryService", interfaces: "IAuditQueryService" },
        },
      ],
    },
    {
      filename: "src/infrastructure/security/bcryptPasswordHasher.adapter.ts",
      code: 'import type { Hasher } from "bcrypt";\nexport class BcryptPasswordHasherAdapter implements Hasher {}',
      errors: [{ messageId: "notAPort" }],
    },
    {
      filename: "src/infrastructure/postgresPool.factory.ts",
      code: "export class PostgresPoolFactory {}",
      options: [{ kinds: ["factory"] }],
      errors: [{ messageId: "missingPort" }],
    },
  ],
});
