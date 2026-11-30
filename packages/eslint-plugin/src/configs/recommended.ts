import type { TSESLint } from "@typescript-eslint/utils";
import { rules } from "../rules/index.js";

/**
 * Every rule whose `meta.docs.recommended` is true, at severity "error".
 */
export const recommendedRules: TSESLint.Linter.RulesRecord = Object.fromEntries(
  Object.entries(rules)
    .filter(([, rule]) => rule.meta.docs?.recommended === true)
    .map(([name]) => [`ddd/${name}`, "error" as const]),
);
