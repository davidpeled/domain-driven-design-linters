import type { TSESLint } from "@typescript-eslint/utils";
import { createRequire } from "node:module";
import { recommendedRules } from "./configs/recommended.js";
import { rules } from "./rules/index.js";

const require = createRequire(import.meta.url);
const { name, version } = require("../package.json") as { name: string; version: string };

const plugin = {
  meta: { name, version },
  rules,
  configs: {} as Record<"recommended", TSESLint.FlatConfig.Config>,
} satisfies TSESLint.FlatConfig.Plugin;

plugin.configs.recommended = {
  name: "ddd/recommended",
  plugins: { ddd: plugin },
  rules: recommendedRules,
};

export default plugin;
export { rules };
export type { DddRule } from "./rules/index.js";
export type { DddSettings } from "./utils/settings.js";
