import { portsTypesOnly } from "../../src/rules/ports-types-only.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();
const port = "src/domain/interfaces/userRepository.interface.ts";

ruleTester.run("ports-types-only", portsTypesOnly, {
  valid: [
    {
      filename: port,
      code: `
        import type { User } from "../contracts/user.contract.js";
        export interface IUserRepository { findById(id: string): Promise<User | null>; }
        export type UserId = string;
        export type { User };
        export * from "./other.interface.js";
        declare const brand: unique symbol;
      `,
    },
    {
      filename: "src/domain/interfaces/authenticationStrategy.interface.ts",
      code: `
        export interface IStrategy { kind: string }
        export interface IRedirectStrategy extends IStrategy { redirect(): string }
        export function isRedirect(s: IStrategy): s is IRedirectStrategy { return "redirect" in s; }
      `,
    },
    // Contracts may hold `as const` objects and guards; only ports are types-only.
    {
      filename: "src/domain/contracts/user.contract.ts",
      code: 'export const UserStatus = { Active: "active" } as const;',
    },
    // Files outside layers are ignored.
    { filename: "tests/fakes/inMemory.interface.ts", code: "export const x = 1;" },
  ],
  invalid: [
    {
      filename: port,
      code: "export const DEFAULT_LIMIT = 10;\nexport class UserRepository {}\nexport default function create() {}",
      errors: [
        { messageId: "runtimeCode", line: 1 },
        { messageId: "runtimeCode", line: 2 },
        { messageId: "runtimeCode", line: 3 },
      ],
    },
    {
      filename: "src/application/interfaces/notifier.ts",
      code: "export enum Channel { Email }",
      errors: [{ messageId: "runtimeCode" }],
    },
    {
      filename: "src/domain/interfaces/authenticationStrategy.interface.ts",
      code: 'export function isRedirect(s: { kind: string }): s is { kind: "redirect" } { return true; }',
      options: [{ allowTypeGuards: false }],
      errors: [{ messageId: "runtimeCode" }],
    },
  ],
});
