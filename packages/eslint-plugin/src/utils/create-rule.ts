import { ESLintUtils } from "@typescript-eslint/utils";

/**
 * Base URL for rule documentation. Update once the repository exists.
 */
const DOCS_BASE_URL =
  "https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/eslint-plugin/rules";

export interface DddRuleDocs {
  /** Whether the rule is enabled in the `recommended` config. */
  recommended?: boolean;
  /** Whether the rule needs type information (parserOptions.projectService). */
  requiresTypeChecking?: boolean;
}

/**
 * Factory for every rule in this plugin. Gives rules typed options,
 * typed message ids and a docs URL derived from the rule name.
 */
export const createRule = ESLintUtils.RuleCreator<DddRuleDocs>(
  (name) => `${DOCS_BASE_URL}/${name}.md`,
);
