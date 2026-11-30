import { RuleTester } from "@typescript-eslint/rule-tester";
import * as vitest from "vitest";

// Wire the typescript-eslint RuleTester into Vitest.
RuleTester.afterAll = vitest.afterAll;
RuleTester.describe = vitest.describe;
RuleTester.describeSkip = vitest.describe.skip;
RuleTester.it = vitest.it;
RuleTester.itOnly = vitest.it.only;
RuleTester.itSkip = vitest.it.skip;

/** Create a RuleTester that parses TypeScript. Pass `settings` to test `settings.ddd`. */
export function createRuleTester(settings?: Record<string, unknown>): RuleTester {
  return new RuleTester({
    languageOptions: {
      parserOptions: {
        ecmaVersion: "latest",
        sourceType: "module",
      },
    },
    ...(settings ? { settings } : {}),
  });
}
